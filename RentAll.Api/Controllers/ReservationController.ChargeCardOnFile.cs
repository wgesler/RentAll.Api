using RentAll.Api.Dtos.Reservations.Reservations;
using RentAll.Domain.Models.Accounting;

namespace RentAll.Api.Controllers;

public partial class ReservationController
{
    /// <summary>
    /// What the Charge Card on File dialog offers: the tenant's cards saved with Number (default first), each with its
    /// card type's surcharge percentage, and the balance due before surcharge.
    /// </summary>
    [HttpGet("{reservationId:guid}/charge-card-on-file/options")]
    public async Task<IActionResult> GetChargeCardOnFileOptions(Guid reservationId, [FromQuery] Guid? contactId = null)
    {
        int? officeId = null;
        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("Reservation not found");
            officeId = reservation.OfficeId;
            var payerError = await UseTenantIncidentalsPayerAsync(reservation, contactId);
            if (payerError != null)
                return BadRequest(payerError);

            var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(reservation.OrganizationId, reservation.OfficeId);
            var response = new ChargeCardOnFileOptionsResponseDto();
            foreach (var card in await GetChargeableCardsAsync(reservation))
            {
                response.Cards.Add(new ChargeCardOptionDto
                {
                    ContactCardId = card.ContactCardId,
                    Label = CardLabel(card),
                    CardTypeId = card.CardTypeId,
                    ExpirationDate = card.ExpirationDate,
                    SurchargePercent = card.DisableSurcharge ? 0 : accountingOffice?.GetCreditCardFeePercentage((CardType)card.CardTypeId) ?? 0,
                    IsDefault = card.IsDefault
                });
            }

            // Everything owed, before surcharge: a plan for more than any balance covers every unpaid invoice.
            var everything = await _accountingManager.PlanCardSurchargeAsync(reservation, decimal.MaxValue / 2, CardType.Visa, disableSurcharge: true, TenantPayerContactId(reservation));
            response.BalanceDue = everything.ChargeAmount;
            response.Invoices = everything.Items
                .Select(item => new ChargeCardInvoiceDueDto { InvoiceId = item.InvoiceId, InvoiceCode = item.InvoiceCode, BalanceDue = item.ChargeAmount })
                .ToList();
            return Ok(response);
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "GetChargeCardOnFileOptions", officeId);
            return ServerError("An error occurred while loading the cards on file");
        }
    }

    /// <summary>
    /// Charges the card staff picked (the tenant's default when none is given) for the amount entered plus that card
    /// type's surcharge. The charge is split across the reservation's unpaid invoices oldest first; once approved, each
    /// invoice's creation-time surcharge is replaced with this card's surcharge on its share, and the payment is applied.
    /// </summary>
    [HttpPost("{reservationId:guid}/charge-card-on-file")]
    public async Task<IActionResult> ChargeCardOnFile(Guid reservationId, [FromBody] ChargeCardOnFileRequestDto dto, [FromQuery] Guid? contactId = null)
    {
        if (dto == null)
            return BadRequest("Charge data is required");
        dto.ReservationId = reservationId;
        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        var amount = dto.Amount;
        int? officeId = null;
        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("Reservation not found");
            officeId = reservation.OfficeId;
            var payerError = await UseTenantIncidentalsPayerAsync(reservation, contactId);
            if (payerError != null)
                return BadRequest(payerError);

            var organization = await _organizationRepository.GetOrganizationByIdAsync(CurrentOrganizationId);
            if (organization == null)
                return NotFound("Organization not found");

            var cards = await GetChargeableCardsAsync(reservation);
            var card = dto.ContactCardId is > 0
                ? cards.FirstOrDefault(item => item.ContactCardId == dto.ContactCardId)
                : cards.FirstOrDefault(item => item.IsDefault) ?? cards.FirstOrDefault();
            if (card == null)
                return BadRequest(dto.ContactCardId is > 0
                    ? "That card isn't on file for this reservation's tenant."
                    : "This reservation's tenant has no card on file from Number.");
            var cardLabel = CardLabel(card);

            // Check everything needed to record the payment before charging, so a card is never
            // charged for money that can't be applied.
            if (await ResolveCreditCardPaymentCostCodeAsync(reservation.OrganizationId, reservation.OfficeId) == null)
                return BadRequest("This office has no active Payment cost code for credit cards.");
            var plan = await _accountingManager.PlanCardSurchargeAsync(reservation, amount, (CardType)card.CardTypeId, card.DisableSurcharge, TenantPayerContactId(reservation), dto.InvoiceIds);
            if (plan.Items.Count == 0)
                return BadRequest("This reservation has no unpaid invoices to apply the charge to.");

            var office = await _organizationRepository.GetOfficeByIdAsync(reservation.OfficeId, CurrentOrganizationId);
            var referenceNo = (office?.UseExternalRefNo == true ? reservation.ExternalRefNo : reservation.ReservationCode)?.Trim();
            var total = plan.TotalAmount;

            var result = await WithNumberSessionAsync(organization, reservation.OfficeId,
                session => _numberService.ChargeStoredCardAsync(session, new NumberStoredCardCharge
                {
                    ConsentId = card.NumberConsentId!.Value,
                    Amount = total,
                    ServiceDescription = $"Reservation {referenceNo ?? reservation.ReservationCode}",
                    ClientRefId = referenceNo ?? reservation.ReservationCode,
                    RpGuid = reservation.ReservationId.ToString(),
                    User = CurrentUser.ToString()
                }, HttpContext.RequestAborted), HttpContext.RequestAborted);

            ChargeCardOnFileResponseDto WithPlan(ChargeCardOnFileResponseDto response)
            {
                response.ChargeAmount = plan.ChargeAmount;
                response.SurchargePercent = plan.SurchargePercent;
                response.SurchargeAmount = plan.SurchargeAmount;
                return response;
            }

            if (!result.Approved)
            {
                _logger.LogError("[Number ChargeDeclined] ReservationId={ReservationId} ContactCardId={ContactCardId} ConsentID={ConsentId} Amount={Amount} TxID={TxId} ErrCode={ErrCode} Message={Message}",
                    reservation.ReservationId, card.ContactCardId, card.NumberConsentId, total, result.TxId, result.ErrCode, result.Message);
                // A decline is a normal answer, not a failed request: the dialog shows Number's code and message.
                return Ok(WithPlan(new ChargeCardOnFileResponseDto(result, total, 0, cardLabel)));
            }

            // Number says the approved amount can differ from the requested one; trust what it approved.
            var approved = result.ApprovedTotal > 0 ? result.ApprovedTotal
                : result.AuthorizedAmount > 0 ? result.AuthorizedAmount
                : result.IsPartialApproval ? 0 : total;
            if (approved <= 0)
            {
                _logger.LogError("[Number ChargeNotRecorded] ReservationId={ReservationId} TxID={TxId} Reason=ApprovedAmountUnclear", reservation.ReservationId, result.TxId);
                return Ok(WithPlan(new ChargeCardOnFileResponseDto(result, total, approved, cardLabel,
                    message: $"Number approved transaction {result.TxId} but did not report the approved amount. Record the payment by hand.")));
            }

            var isPartialApproval = result.IsPartialApproval || approved < total;
            Payment? payment = null;
            string? note = null;
            // The card is already charged here: a failure from now on must still report the approval, never "not completed".
            try
            {
                if (!isPartialApproval)
                {
                    // Approved in full: put this card's surcharge on each invoice, then apply the payment to match exactly.
                    await _accountingManager.ApplyCardSurchargePlanAsync(reservation, plan, cardLabel, CurrentUser);
                    var allocations = plan.Items
                        .Select(item => new PaymentInvoiceAllocation { InvoiceId = item.InvoiceId, Amount = item.ChargeAmount + item.SurchargeAmount, Description = $"Number card on file charge {cardLabel} (TxID {result.TxId})" })
                        .ToList();
                    payment = await RecordNumberPaymentAsync(reservation, new NumberPaymentToRecord(
                        result.TxId, approved, total, false, cardLabel, result.TxnCode,
                        "Number card on file charge", CurrentUser), allocations);
                }
                else
                {
                    // Partly approved: the invoices keep their surcharges; the payment is applied oldest first.
                    payment = await RecordNumberPaymentAsync(reservation, new NumberPaymentToRecord(
                        result.TxId, approved, total, true, cardLabel, result.TxnCode,
                        "Number card on file charge", CurrentUser), onlyInvoiceIds: dto.InvoiceIds);
                    note = $"Number approved {approved:0.00} of {total:0.00}. The invoices' surcharges were not changed; adjust them by hand if needed.";
                }
            }
            catch (Exception recordEx)
            {
                _logger.LogError(recordEx, "[Number ChargeNotRecorded] ReservationId={ReservationId} TxID={TxId} Approved={Approved} Reason={Reason}",
                    reservation.ReservationId, result.TxId, approved, recordEx.Message);
                payment = null;
                note = $"Number approved transaction {result.TxId} for {approved:0.00}, but the payment could not be recorded ({recordEx.Message}). Record it by hand.";
            }

            var response = WithPlan(new ChargeCardOnFileResponseDto(result, total, approved, cardLabel, payment,
                payment == null ? (note ?? $"Number approved transaction {result.TxId} for {approved:0.00}, but the payment could not be recorded. Record it by hand.") : note));

            _logger.LogError("[Number CardCharged] ReservationId={ReservationId} TxID={TxId} ContactCardId={ContactCardId} Charges={Charges} Surcharge={Surcharge} Requested={Requested} Approved={Approved} PaymentId={PaymentId}",
                reservation.ReservationId, result.TxId, card.ContactCardId, plan.ChargeAmount, plan.SurchargeAmount, total, approved, payment?.PaymentId);
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            LogApplicationError(ex, "ChargeCardOnFile", officeId);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "ChargeCardOnFile", officeId);
            return ServerError("An error occurred while charging the card on file");
        }
    }

    // The payer's cards saved with Number (the reservation's first contact, or its Tenant Incidentals tenant), default first, then newest.
    private async Task<List<ContactCard>> GetChargeableCardsAsync(Reservation reservation)
    {
        var contact = await ResolvePayerContactAsync(reservation);
        if (contact == null)
            return [];

        var cards = (await _contactRepository.GetContactCardsByContactIdAsync(contact.ContactId, contact.OrganizationId)).ToList();
        // Cards saved before multiple cards may only be linked through the contact.
        if (contact.ContactCardId is > 0 && cards.All(card => card.ContactCardId != contact.ContactCardId))
        {
            var current = await _contactRepository.GetContactCardByIdAsync(contact.ContactCardId.Value, contact.OrganizationId, contact.OfficeId);
            if (current != null)
            {
                current.IsDefault = true;
                cards.Insert(0, current);
            }
        }

        return cards
            .Where(card => card.NumberConsentId is > 0)
            .OrderByDescending(card => card.IsDefault)
            .ThenByDescending(card => card.ContactCardId)
            .ToList();
    }

    private static string CardLabel(ContactCard card)
        => string.IsNullOrWhiteSpace(card.LastFour) ? ((CardType)card.CardTypeId).ToString() : $"{(CardType)card.CardTypeId} ending {card.LastFour}";
}
