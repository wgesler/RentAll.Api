using Microsoft.Extensions.Logging;
using RentAll.Domain.Constants;
using RentAll.Domain.Enums;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Accounting;
using RentAll.Domain.Models.PaymentGateways;
using System.Collections.Concurrent;

namespace RentAll.Domain.Managers;

public partial class PaymentGatewayManager
{
    // One save at a time per card: the pay-response page and the provider's background notice can arrive together.
    private static readonly ConcurrentDictionary<long, SemaphoreSlim> CardSaveLocks = new();

    #region Card Form
    /// <summary>
    /// Starts a Save Card on File form for the reservation: $0 and no subscription, so the provider saves the card as
    /// an annual consent that staff charge later. The payer is returned to redirectUrl.
    /// </summary>
    public async Task<string> CreateCardFormUrlAsync(Organization organization, Reservation reservation, Guid? payerContactId, string redirectUrl, CancellationToken cancellationToken = default)
    {
        var office = await _organizationRepository.GetOfficeByIdAsync(reservation.OfficeId, reservation.OrganizationId);
        var referenceNo = office?.UseExternalRefNo == true ? reservation.ExternalRefNo : reservation.ReservationCode;
        if (string.IsNullOrWhiteSpace(referenceNo))
            throw new InvalidOperationException(office?.UseExternalRefNo == true ? "This reservation does not have an external reference number." : "Reservation code is required.");

        var contact = await GetPayerContactAsync(reservation, payerContactId);

        var payerName = PayerName(contact, reservation);
        var cardForm = new PaymentGatewayCardForm
        {
            RedirectUrl = redirectUrl,
            ReferenceId = referenceNo.Trim(),
            ReferenceGuid = reservation.ReservationId,
            Amount = 0,
            FirstName = payerName.First,
            LastName = payerName.Last,
            Email = contact?.Email?.Trim() ?? string.Empty,
            Phone = contact?.Phone?.Trim() ?? string.Empty,
            StreetAddress = contact?.Address1?.Trim() ?? string.Empty,
            City = contact?.City?.Trim() ?? string.Empty,
            State = contact?.State?.Trim() ?? string.Empty,
            Zip = contact?.Zip?.Trim() ?? string.Empty
        };
        var gateway = await _paymentGatewayProvider.GetForOfficeAsync(organization.OrganizationId, reservation.OfficeId);
        return await gateway.CreateCardFormUrlAsync(organization, reservation.OfficeId, cardForm, cancellationToken);
    }
    #endregion

    #region Card Saved
    /// <summary>Save-card form: no charge, just a saved card to keep on the reservation and its contact.</summary>
    public async Task<PaymentGatewayCardSaveOutcome> SaveCardAsync(Organization organization, Reservation reservation, long cardId, Guid? payerContactId, CancellationToken cancellationToken = default)
    {
        var gate = CardSaveLocks.GetOrAdd(cardId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            return await SaveCardCoreAsync(organization, reservation, cardId, payerContactId, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<PaymentGatewayCardSaveOutcome> SaveCardCoreAsync(Organization organization, Reservation reservation, long cardId, Guid? payerContactId, CancellationToken cancellationToken)
    {
        var gateway = await _paymentGatewayProvider.GetForOfficeAsync(organization.OrganizationId, reservation.OfficeId);
        var card = await gateway.GetSavedCardAsync(organization, reservation.OfficeId, cardId, cancellationToken);
        var outcome = new PaymentGatewayCardSaveOutcome { Card = card };
        if (card == null)
        {
            _logger.LogError("[Number PaymentNotVerified] ConsentID={ConsentId} Reason=ConsentNotFoundAtNumber", cardId);
            outcome.StatusCode = 400;
            outcome.Message = "Saved card could not be verified";
            return outcome;
        }

        _logger.LogInformation("[Number ConsentDetail] ConsentID={ConsentId} IsEnabled={IsEnabled} RPGUID={RpGuid} CustomerRefID={CustomerRefId} CardType={CardType} LastFour={LastFour} Exp={Exp}",
            card.Id, card.IsEnabled, card.ReferenceGuid, card.CustomerRefId, card.CardType, card.LastFour, card.ExpDate);

        // Number's sample consent has a blank RPGUID, so a blank one is accepted; a different one is not.
        if (!string.IsNullOrWhiteSpace(card.ReferenceGuid)
            && !(Guid.TryParse(card.ReferenceGuid, out var cardGuid) && cardGuid == reservation.ReservationId))
        {
            _logger.LogError("[Number PaymentNotVerified] ConsentID={ConsentId} Reason=ReservationMismatch ConsentRPGUID={ConsentRpGuid} ReservationId={ReservationId}",
                card.Id, card.ReferenceGuid, reservation.ReservationId);
            outcome.StatusCode = 400;
            outcome.Message = "Saved card does not match the reservation";
            return outcome;
        }
        if (!card.IsEnabled)
        {
            _logger.LogError("[Number ConsentDisabled] ConsentID={ConsentId} ReservationId={ReservationId}", card.Id, reservation.ReservationId);
            return outcome;
        }

        outcome.ContactCardId = await SaveContactCardAsync(reservation, card, payerContactId);
        return outcome;
    }

    /// <summary>
    /// Saves the card Number kept on file as the card on file of the reservation's first contact (the payer
    /// on the payment form). Only Number's token, last four, type, name and expiration are stored.
    /// Returns the contact card it was saved as, or null when it wasn't.
    /// </summary>
    private async Task<int?> SaveContactCardAsync(Reservation reservation, PaymentGatewayCard card, Guid? payerContactId)
    {
        var cardId = card.Id;
        if (cardId <= 0 || cardId > int.MaxValue)
            return null;

        try
        {
            var contact = await GetPayerContactAsync(reservation, payerContactId);
            if (contact == null || contact.OrganizationId != reservation.OrganizationId)
            {
                _logger.LogError("[Number CardNotSaved] ConsentID={ConsentId} ReservationId={ReservationId} Reason=NoContact", cardId, reservation.ReservationId);
                return null;
            }

            var cardTypeId = MapNumberCardType(card.CardType);
            if (cardTypeId == null)
                _logger.LogWarning("[Number CardTypeUnknown] ConsentID={ConsentId} CardType={CardType}; saved as Visa", cardId, card.CardType);

            var name = string.Join(' ', new[] { card.FirstName, card.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()));

            var saved = await _contactManager.SaveNumberCardAsync(contact, new ContactCard
            {
                CardTypeId = cardTypeId ?? (int)CardType.Visa,
                CardName = name,
                LastFour = ContactManager.ExtractLastFour(card.LastFour),
                ExpirationDate = NormalizeExpiration(card.ExpDate),
                NumberConsentId = (int)cardId
            }, SystemConstants.SystemUserId);

            _logger.LogError("[Number CardSaved] ConsentID={ConsentId} ContactId={ContactId} ContactCardId={ContactCardId}",
                cardId, contact.ContactId, saved.ContactCardId);
            return saved.ContactCardId;
        }
        catch (Exception ex)
        {
            // The token is still on the reservation; the card can be saved again later.
            _logger.LogError(ex, "[Number CardNotSaved] ConsentID={ConsentId} ReservationId={ReservationId}", cardId, reservation.ReservationId);
            return null;
        }
    }

    // Number uses both names (Visa) and codes (VI, MC, DS, AX, DC) depending on the call.
    private static int? MapNumberCardType(string? cardType)
    {
        var value = new string((cardType ?? string.Empty).Where(char.IsLetter).ToArray()).ToUpperInvariant();
        return value switch
        {
            "VISA" or "VI" => (int)CardType.Visa,
            "MC" or "MASTERCARD" or "MASTER" => (int)CardType.MasterCard,
            "DS" or "DI" or "DISC" or "DISCOVER" => (int)CardType.Discover,
            "AMEX" or "AMERICANEXPRESS" or "AX" or "AE" => (int)CardType.AmericanExpress,
            "DC" or "DINERS" or "DINERSCLUB" => (int)CardType.Diners,
            _ => null
        };
    }

    // Number returns "12/28" or "1228". Store MM/YY.
    private static string? NormalizeExpiration(string? expireDate)
    {
        var digits = new string((expireDate ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length == 6)
            digits = digits[..2] + digits[4..];
        return digits.Length == 4 ? $"{digits[..2]}/{digits[2..]}" : null;
    }
    #endregion

    #region Bank Saved
    /// <summary>
    /// ACH Debit: saves the payer's bank account with the provider (no debit) and keeps the returned token on the
    /// payer contact's bank account (ContactBank), with the account number encrypted. Completes the payment link.
    /// bank: the account details the payer typed (type, name, bank name, routing, last four).
    /// </summary>
    public async Task<PaymentGatewayBankSaveOutcome> SavePayRequestBankAsync(PaymentLink link, Organization organization, Reservation reservation, Guid? payerContactId, bool isContactOnly, PaymentGatewayBankAccount bankAccount, ContactBank bank, string accountDigits, CancellationToken cancellationToken = default)
    {
        var office = await _organizationRepository.GetOfficeByIdAsync(reservation.OfficeId, reservation.OrganizationId);
        var referenceNo = (office?.UseExternalRefNo == true ? reservation.ExternalRefNo : reservation.ReservationCode)?.Trim();
        var contact = await GetPayerContactAsync(reservation, payerContactId);

        bankAccount.Email = contact?.Email?.Trim();
        bankAccount.Phone = contact?.Phone?.Trim();
        bankAccount.Address1 = contact?.Address1?.Trim();
        bankAccount.City = contact?.City?.Trim();
        bankAccount.State = contact?.State?.Trim();
        bankAccount.Zip = contact?.Zip?.Trim();
        bankAccount.ServiceDescription = isContactOnly ? "Payment method on file" : $"Reservation {referenceNo ?? reservation.ReservationCode}";
        bankAccount.ClientRefId = referenceNo ?? reservation.ReservationCode;
        bankAccount.ReferenceGuid = reservation.ReservationId.ToString();

        var gateway = await _paymentGatewayProvider.GetForOfficeAsync(organization.OrganizationId, reservation.OfficeId);
        var result = await gateway.SaveBankAccountAsync(organization, reservation.OfficeId, bankAccount, cancellationToken);
        if (!result.Saved || result.BankId > int.MaxValue)
        {
            _logger.LogError("[Number BankAccountNotSaved] ReservationId={ReservationId} ErrCode={ErrCode} ErrMsg={ErrMsg} RespMsg={RespMsg}",
                reservation.ReservationId, result.ErrCode, result.ErrMsg, result.RespMsg);
            return new PaymentGatewayBankSaveOutcome { Result = result };
        }

        bank.OrganizationId = reservation.OrganizationId;
        bank.OfficeId = reservation.OfficeId;
        bank.NumberConsentId = (int)result.BankId;
        bank.ReservationId = isContactOnly ? null : reservation.ReservationId;
        bank.AuthorizedOn = DateTimeOffset.UtcNow;
        // The tenant contact's bank account (ContactBank) is created or replaced and linked. Without a contact, the
        // account is kept on its own row for the reservation.
        var saved = contact != null
            ? await _contactManager.SaveContactBankAsync(contact, bank, accountDigits, link.CreatedBy)
            : await _contactManager.UpsertContactBankAsync(reservation.OrganizationId, reservation.OfficeId, null, bank, accountDigits);
        await _accountingRepository.CompletePaymentLinkByTokenAsync(link.Token);
        _logger.LogError("[Number BankAccountSaved] ReservationId={ReservationId} ConsentID={ConsentId} AccountLast4={AccountLast4}",
            reservation.ReservationId, saved.NumberConsentId, saved.LastFour);
        return new PaymentGatewayBankSaveOutcome { SavedBank = saved };
    }
    #endregion

    #region Payer Cards And Banks
    /// <summary>
    /// contactId other than the reservation's contact must be its Tenant Incidentals tenant; it then pays for this request
    /// (payment email, card / bank on file, charges). PayerContactId is null when the reservation's own contact pays;
    /// ErrorMessage is set when contactId is neither.
    /// </summary>
    public async Task<(Guid? PayerContactId, string? ErrorMessage)> ResolveTenantIncidentalsPayerAsync(Reservation reservation, Guid? contactId)
    {
        // The main contact is never the tenant: they pay as the reservation's contact.
        if (contactId is not { } payerId || payerId == Guid.Empty || reservation.ContactIds.FirstOrDefault() == payerId)
            return (null, null);
        // A tenant payer only when the reservation has a company and this contact is its Tenant Incidentals tenant.
        var tenantIncidentals = await _reservationRepository.GetTenantIncidentalsByReservationIdAsync(reservation.ReservationId, reservation.OrganizationId);
        if (reservation.CompanyId is not { } companyId || companyId == Guid.Empty || payerId == companyId || tenantIncidentals == null || tenantIncidentals.TenantContactId != payerId)
            return (null, "This contact is not the reservation's contact or its Tenant Incidentals tenant.");
        return (payerId, null);
    }

    /// <summary>The card is also the reservation's card on file only when the payer is the reservation's own contact.</summary>
    public static bool PayerIsReservationContact(Reservation reservation, Guid? payerContactId, bool isContactOnly)
    {
        if (isContactOnly)
            return false;
        return payerContactId is not Guid payerId
            || payerId == Guid.Empty
            || payerId == reservation.ContactIds.FirstOrDefault();
    }

    /// <summary>
    /// A contact with no current or future reservation: an unsaved stand-in so the payment steps work for the contact
    /// alone. Its id is the contact's (the card processor's reference), its code the contact's code; nothing about it is
    /// saved as a reservation. Its name is the contact's first and last name, else company, display or full name.
    /// </summary>
    public Reservation BuildContactOnlyPaymentReservation(Contact contact, int officeId)
    {
        var name = string.Join(' ', new[] { contact.FirstName, contact.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()));
        if (string.IsNullOrWhiteSpace(name))
            name = (contact.CompanyName ?? contact.DisplayName ?? contact.FullName ?? string.Empty).Trim();
        return new Reservation
        {
            ReservationId = contact.ContactId,
            OrganizationId = contact.OrganizationId,
            OfficeId = officeId,
            ReservationCode = contact.ContactCode,
            ExternalRefNo = contact.ContactCode,
            ContactIds = new List<Guid> { contact.ContactId },
            ContactName = name,
            TenantName = name
        };
    }

    // The payer's cards saved with Number (the reservation's first contact, or its Tenant Incidentals tenant), default first, then newest.
    public async Task<List<ContactCard>> GetChargeableCardsAsync(Reservation reservation, Guid? payerContactId)
    {
        var contact = await GetPayerContactAsync(reservation, payerContactId);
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

    // The payer's bank account saved with Number (ContactBank with an ACH consent): the reservation's first contact, or its Tenant Incidentals tenant.
    public async Task<(long? BankId, string? BankLabel)> GetBankOnFileAsync(Reservation reservation, Guid? payerContactId)
    {
        var contact = await GetPayerContactAsync(reservation, payerContactId);
        if (contact == null || contact.ContactBankId is not > 0)
            return (null, null);

        var bank = await _contactRepository.GetContactBankByIdAsync(contact.ContactBankId.Value, contact.OrganizationId, contact.OfficeId);
        if (bank?.NumberConsentId is not > 0)
            return (null, null);

        var name = string.IsNullOrWhiteSpace(bank.BankName) ? "Bank account" : bank.BankName.Trim();
        var label = string.IsNullOrWhiteSpace(bank.LastFour) ? name : $"{name} ending {bank.LastFour}";
        return (bank.NumberConsentId, label);
    }
    #endregion
}
