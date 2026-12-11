using RentAll.Domain.Models.Accounting;

namespace RentAll.Api.Dtos.Reservations.ReservationPayments;

/// <summary>What the public pay-request page shows: who is asking, and for which reservation. It only saves a card on file; nothing is charged.</summary>
public class PayRequestResponseDto
{
    public string ReservationCode { get; set; } = string.Empty;
    public string OrganizationName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string OfficeName { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public DateTimeOffset ExpiresOn { get; set; }
    public bool IsCompleted { get; set; }
    public bool HasCardOnFile { get; set; }
    public bool CardAvailable { get; set; }
    public bool BankAvailable { get; set; }
    // Credit card surcharge percentages shown in the payment disclosure (0 = no surcharge for that card).
    public decimal VisaSurchargePercent { get; set; }
    public decimal MasterCardSurchargePercent { get; set; }
    public decimal DiscoverSurchargePercent { get; set; }
    public decimal AmexSurchargePercent { get; set; }

    /// <param name="tenantName">The link's payer: the Tenant Incidentals tenant when the link was sent to them, otherwise the reservation's contact.</param>
    /// <param name="contactOnly">No reservation: card on file for the contact only (the page shows no reservation).</param>
    public PayRequestResponseDto(PaymentLink link, Reservation reservation, Organization organization, Office? office, string? logoUrl, AccountingOffice? accountingOffice, string tenantName, bool contactOnly = false)
    {
        var referenceNo = office?.UseExternalRefNo == true ? reservation.ExternalRefNo : reservation.ReservationCode;
        ReservationCode = contactOnly ? string.Empty : string.IsNullOrWhiteSpace(referenceNo) ? reservation.ReservationCode : referenceNo;
        OrganizationName = organization.Name ?? string.Empty;
        DisplayName = organization.DisplayName?.Trim() ?? string.Empty;
        OfficeName = office?.Name ?? string.Empty;
        LogoUrl = logoUrl;
        TenantName = tenantName;
        ExpiresOn = link.ExpiresOn;
        IsCompleted = link.CompletedOn != null;
        HasCardOnFile = !contactOnly && reservation.NumberConsentId is > 0;
        CardAvailable = true;
        // ACH Debit: entered on our page and saved with Number's ACH/Combo (no debit).
        BankAvailable = true;
        VisaSurchargePercent = accountingOffice?.GetCreditCardFeePercentage(CardType.Visa) ?? 0;
        MasterCardSurchargePercent = accountingOffice?.GetCreditCardFeePercentage(CardType.MasterCard) ?? 0;
        DiscoverSurchargePercent = accountingOffice?.GetCreditCardFeePercentage(CardType.Discover) ?? 0;
        AmexSurchargePercent = accountingOffice?.GetCreditCardFeePercentage(CardType.AmericanExpress) ?? 0;
    }
}
