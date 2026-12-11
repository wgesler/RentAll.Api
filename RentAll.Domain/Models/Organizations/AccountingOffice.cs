using RentAll.Domain.Enums;

namespace RentAll.Domain.Models;

public class AccountingOffice
{
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address1 { get; set; } = string.Empty;
    public string? Address2 { get; set; }
    public string? Suite { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Zip { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Fax { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Website { get; set; }
    public string? BankName { get; set; }
    public string? BankRouting { get; set; }
    public string? BankSwiftCode { get; set; }
    public string? BankAddress { get; set; }
    public string? BankPhone { get; set; }
    public string? AccountNo { get; set; }
    public string? AccountNoLastFour { get; set; }
    public int? AccountChartOfAccountId { get; set; }
    public int StartMonth { get; set; } = 1;
    public int StartYear { get; set; } = 2026;
    public int InvoiceStartMonth { get; set; } = 6;
    public int InvoiceStartYear { get; set; } = 2026;
    public int YearEndMonth { get; set; } = 12;
    public int YearEndDay { get; set; } = 31;
    public int SoftClosedMonth { get; set; } = 12;
    public int SoftClosedYear { get; set; } = 2020;
    public int HardClosedMonth { get; set; } = 12;
    public int HardClosedYear { get; set; } = 2020;
    public int WorkOrderNo { get; set; }
    public int PaymentIntegrationTypeId { get; set; }
    public int? MerchId { get; set; }
    public decimal VisaFeePercentage { get; set; }
    public decimal McFeePercentage { get; set; }
    public decimal AmexFeePercentage { get; set; }
    public decimal DiscoverFeePercentage { get; set; }
    public decimal DinersFeePercentage { get; set; }
    public decimal AchDebitFee { get; set; }
    public int? DefaultTenantIncAccountId { get; set; }
    public int? DefaultTenantExpAccountId { get; set; }
    public int? DefaultOwnerIncAccountId { get; set; }
    public int? DefaultOwnerExpAccountId { get; set; }
    public int? DefaultCompanyExpAccountId { get; set; }
    public int? DefaultPmUtilityIncAccountId { get; set; }
    public int? DefaultLaborIncAccountId { get; set; }
    public int? DefaultLinenTowelIncAccountId { get; set; }
    public int? DefaultDepartureIncAccountId { get; set; }
    public int? DefaultDepartureExpAccountId { get; set; }
    public int? DefaultBankAccountId { get; set; }
    public int? DefaultActRcvableAccountId { get; set; }
    public int? DefaultActPayableAccountId { get; set; }
    public int? DefaultUndepFundsAccountId { get; set; }
    public int? DefaultEscrowDepositAccountId { get; set; }
    public int? DefaultEscrowOwnersAccountId { get; set; }
    public int? DefaultEscrowSecDepAccountId { get; set; }
    public int? DefaultEscrowSdwAccountId { get; set; }
    public int? DefaultOwnActPayableAccountId { get; set; }
    public int? DefaultPrePayAccountId { get; set; }
    public int? DefaultRetainedEarningsAccountId { get; set; }
    public int? DefaultInterOfficeAccountId { get; set; }
    public string? LogoPath { get; set; }
    public string? CheckStockPath { get; set; }
    public string CheckHtml { get; set; } = "[]";
    public int CurrentCheckNumber { get; set; } = 1;
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }
    public List<BankCard> BankCards { get; set; } = new();
    public List<BankAccount> Banks { get; set; } = new();

    /// <summary>The surcharge percentage for a card type, charged when a card of that type pays an invoice.</summary>
    public decimal GetCreditCardFeePercentage(CardType cardType)
    {
        return cardType switch
        {
            CardType.Visa => VisaFeePercentage,
            CardType.MasterCard => McFeePercentage,
            CardType.AmericanExpress => AmexFeePercentage,
            CardType.Discover => DiscoverFeePercentage,
            CardType.Diners => DinersFeePercentage,
            _ => 0
        };
    }
}
