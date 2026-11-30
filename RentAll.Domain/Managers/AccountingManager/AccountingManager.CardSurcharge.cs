using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

public partial class AccountingManager
{
    // The surcharge line added when an invoice is created (the tenant's default card type). Charging a card replaces it.
    private const string CreditCardSurchargeDescription = "Credit Card Surcharge Fee";

    #region Card Surcharge
    /// <summary>
    /// The surcharge percentage for a new invoice on a Credit Card reservation: the tenant's default card type, or none
    /// when the tenant has no card yet (the charge adds it then).
    /// </summary>
    private async Task<decimal> GetCreditCardSurchargePercentageAsync(Reservation reservation)
    {
        if (!BillingMethodHelper.IsCreditCard(reservation.BillingMethod))
            return 0;

        var cardType = await ResolveDefaultCardTypeAsync(reservation);
        if (cardType == null)
            return 0;

        var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(reservation.OrganizationId, reservation.OfficeId);
        return accountingOffice?.GetCreditCardFeePercentage(cardType.Value) ?? 0;
    }

    // The card type of the reservation's first contact's default card.
    private async Task<CardType?> ResolveDefaultCardTypeAsync(Reservation reservation)
    {
        var contactId = reservation.ContactIds.FirstOrDefault(id => id != Guid.Empty);
        if (contactId == Guid.Empty)
            return null;

        var contact = await _contactRepository.GetContactByIdsAsync(contactId, reservation.OrganizationId);
        if (contact?.ContactCardId is not > 0)
            return null;

        var card = await _contactRepository.GetContactCardByIdAsync(contact.ContactCardId.Value, contact.OrganizationId, contact.OfficeId);
        return card == null ? null : (CardType)card.CardTypeId;
    }

    /// <summary>
    /// Splits a card charge across the reservation's unpaid invoices, oldest first, with the card type's surcharge on
    /// each invoice's share. Reads only: nothing changes until <see cref="ApplyCardSurchargePlanAsync"/>.
    /// An invoice's creation-time surcharge doesn't count toward what it owes, because the charge replaces it.
    /// </summary>
    public async Task<CardSurchargePlan> PlanCardSurchargeAsync(Reservation reservation, decimal amount, CardType cardType)
    {
        var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(reservation.OrganizationId, reservation.OfficeId);
        var plan = new CardSurchargePlan { SurchargePercent = accountingOffice?.GetCreditCardFeePercentage(cardType) ?? 0 };

        var invoices = await _accountingRepository.GetInvoicesAsync(new InvoiceGetCriteria
        {
            OrganizationId = reservation.OrganizationId,
            OfficeIds = reservation.OfficeId.ToString(),
            ReservationId = reservation.ReservationId,
            IsActive = true,
            IncludeInactive = false,
            IncludePaid = false
        });

        var remaining = amount;
        foreach (var listed in invoices.OrderBy(invoice => invoice.InvoiceDate).ThenBy(invoice => invoice.InvoiceCode, StringComparer.OrdinalIgnoreCase))
        {
            if (remaining <= 0)
                break;

            var invoice = await _accountingRepository.GetInvoiceByIdAsync(listed.InvoiceId, reservation.OrganizationId);
            if (invoice == null)
                continue;

            var owed = invoice.TotalAmount - invoice.PaidAmount - CreationSurchargeLines(invoice).Sum(line => line.Amount);
            if (owed <= 0)
                continue;

            var share = Math.Min(remaining, owed);
            plan.Items.Add(new CardSurchargePlanItem
            {
                InvoiceId = invoice.InvoiceId,
                InvoiceCode = invoice.InvoiceCode,
                ChargeAmount = share,
                SurchargeAmount = Math.Round(share * plan.SurchargePercent / 100m, 2, MidpointRounding.AwayFromZero)
            });
            remaining -= share;
        }
        return plan;
    }

    /// <summary>
    /// After the card is approved for the plan's total: on each invoice in the plan, the creation-time surcharge line is
    /// removed and a surcharge line for this charge (the card actually charged) is added. The invoice total follows.
    /// </summary>
    public async Task ApplyCardSurchargePlanAsync(Reservation reservation, CardSurchargePlan plan, string cardLabel, Guid currentUser)
    {
        var costCodeById = await LoadCostCodeByOfficeIdAsync(reservation.OrganizationId, reservation.OfficeId);
        var surchargeCostCodeId = ResolveDefaultCostCodeId(costCodeById, 0, "Credit Card Surcharge");
        var today = DateOnly.FromDateTime(DateTime.Today);

        foreach (var item in plan.Items)
        {
            var invoice = await _accountingRepository.GetInvoiceByIdAsync(item.InvoiceId, reservation.OrganizationId);
            if (invoice == null)
                continue;

            var removed = CreationSurchargeLines(invoice).ToList();
            if (removed.Count == 0 && item.SurchargeAmount == 0)
                continue;

            foreach (var line in removed)
                invoice.LedgerLines.Remove(line);

            if (item.SurchargeAmount != 0)
            {
                var surchargeLine = new LedgerLine
                {
                    InvoiceId = invoice.InvoiceId,
                    ReservationId = reservation.ReservationId,
                    LineNumber = invoice.LedgerLines.Count == 0 ? 1 : invoice.LedgerLines.Max(line => line.LineNumber) + 1,
                    CostCodeId = surchargeCostCodeId,
                    Amount = item.SurchargeAmount,
                    Description = $"{CreditCardSurchargeDescription} ({plan.SurchargePercent:0.##}% {cardLabel})".Trim(),
                    LedgerLineDate = today,
                    CreatedBy = currentUser,
                    ModifiedBy = currentUser
                };
                ApplyTransactionTypeFromCostCode(surchargeLine, costCodeById);
                invoice.LedgerLines.Add(surchargeLine);
            }

            invoice.TotalAmount = invoice.TotalAmount - removed.Sum(line => line.Amount) + item.SurchargeAmount;
            invoice.ModifiedBy = currentUser;
            await UpdateInvoiceAsync(invoice);
        }
    }

    // The surcharge line added when the invoice was created (exact description, not paid by a payment line).
    private static IEnumerable<LedgerLine> CreationSurchargeLines(Invoice invoice)
        => invoice.LedgerLines.Where(line => line.PaymentId == null
            && string.Equals(line.Description.Trim(), CreditCardSurchargeDescription, StringComparison.OrdinalIgnoreCase));
    #endregion
}
