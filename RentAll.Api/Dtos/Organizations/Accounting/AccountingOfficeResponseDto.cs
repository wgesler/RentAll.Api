using RentAll.Api.Dtos.Accounting.BankAccounts;
using RentAll.Api.Dtos.Accounting.BankCards;
using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Organizations.Accounting;

public class AccountingOfficeResponseDto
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
    public string Website { get; set; } = string.Empty;
    public string? BankName { get; set; }
    public string? BankRouting { get; set; }
    public string? BankSwiftCode { get; set; }
    public string? BankAddress { get; set; }
    public string? BankPhone { get; set; }
    public string? AccountNo { get; set; }
    public string? AccountNoLastFour { get; set; }
    public int? AccountChartOfAccountId { get; set; }
    public int StartMonth { get; set; }
    public int StartYear { get; set; }
    public int InvoiceStartMonth { get; set; }
    public int InvoiceStartYear { get; set; }
    public int YearEndMonth { get; set; }
    public int YearEndDay { get; set; }
    public int SoftClosedMonth { get; set; }
    public int SoftClosedYear { get; set; }
    public int HardClosedMonth { get; set; }
    public int HardClosedYear { get; set; }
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
    public FileDetails? FileDetails { get; set; }
    public string? CheckStockPath { get; set; }
    public FileDetails? CheckStockFileDetails { get; set; }
    public string CheckHtml { get; set; } = "[]";
    public int CurrentCheckNumber { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }
    public List<BankCardResponseDto> BankCards { get; set; } = new();
    public List<BankAccountResponseDto> Banks { get; set; } = new();

    public AccountingOfficeResponseDto(AccountingOffice accountingOffice)
    {
        OrganizationId = accountingOffice.OrganizationId;
        OfficeId = accountingOffice.OfficeId;
        Name = accountingOffice.Name;
        Address1 = accountingOffice.Address1;
        Address2 = accountingOffice.Address2;
        Suite = accountingOffice.Suite;
        City = accountingOffice.City;
        State = accountingOffice.State;
        Zip = accountingOffice.Zip;
        Phone = accountingOffice.Phone;
        Fax = accountingOffice.Fax;
        Email = accountingOffice.Email;
        Website = accountingOffice.Website ?? string.Empty;
        BankName = accountingOffice.BankName;
        BankRouting = accountingOffice.BankRouting;
        BankSwiftCode = accountingOffice.BankSwiftCode;
        BankAddress = accountingOffice.BankAddress;
        BankPhone = accountingOffice.BankPhone;
        AccountNo = accountingOffice.AccountNo;
        AccountNoLastFour = accountingOffice.AccountNoLastFour;
        AccountChartOfAccountId = accountingOffice.AccountChartOfAccountId;
        StartMonth = accountingOffice.StartMonth;
        StartYear = accountingOffice.StartYear;
        InvoiceStartMonth = accountingOffice.InvoiceStartMonth;
        InvoiceStartYear = accountingOffice.InvoiceStartYear;
        YearEndMonth = accountingOffice.YearEndMonth;
        YearEndDay = accountingOffice.YearEndDay;
        SoftClosedMonth = accountingOffice.SoftClosedMonth;
        SoftClosedYear = accountingOffice.SoftClosedYear;
        HardClosedMonth = accountingOffice.HardClosedMonth;
        HardClosedYear = accountingOffice.HardClosedYear;
        WorkOrderNo = accountingOffice.WorkOrderNo;
        PaymentIntegrationTypeId = accountingOffice.PaymentIntegrationTypeId;
        MerchId = accountingOffice.MerchId;
        VisaFeePercentage = accountingOffice.VisaFeePercentage;
        McFeePercentage = accountingOffice.McFeePercentage;
        AmexFeePercentage = accountingOffice.AmexFeePercentage;
        DiscoverFeePercentage = accountingOffice.DiscoverFeePercentage;
        DinersFeePercentage = accountingOffice.DinersFeePercentage;
        AchDebitFee = accountingOffice.AchDebitFee;
        DefaultTenantIncAccountId = accountingOffice.DefaultTenantIncAccountId;
        DefaultTenantExpAccountId = accountingOffice.DefaultTenantExpAccountId;
        DefaultOwnerIncAccountId = accountingOffice.DefaultOwnerIncAccountId;
        DefaultOwnerExpAccountId = accountingOffice.DefaultOwnerExpAccountId;
        DefaultCompanyExpAccountId = accountingOffice.DefaultCompanyExpAccountId;
        DefaultPmUtilityIncAccountId = accountingOffice.DefaultPmUtilityIncAccountId;
        DefaultLaborIncAccountId = accountingOffice.DefaultLaborIncAccountId;
        DefaultLinenTowelIncAccountId = accountingOffice.DefaultLinenTowelIncAccountId;
        DefaultDepartureIncAccountId = accountingOffice.DefaultDepartureIncAccountId;
        DefaultDepartureExpAccountId = accountingOffice.DefaultDepartureExpAccountId;
        DefaultBankAccountId = accountingOffice.DefaultBankAccountId;
        DefaultActRcvableAccountId = accountingOffice.DefaultActRcvableAccountId;
        DefaultActPayableAccountId = accountingOffice.DefaultActPayableAccountId;
        DefaultUndepFundsAccountId = accountingOffice.DefaultUndepFundsAccountId;
        DefaultEscrowDepositAccountId = accountingOffice.DefaultEscrowDepositAccountId;
        DefaultEscrowOwnersAccountId = accountingOffice.DefaultEscrowOwnersAccountId;
        DefaultEscrowSecDepAccountId = accountingOffice.DefaultEscrowSecDepAccountId;
        DefaultEscrowSdwAccountId = accountingOffice.DefaultEscrowSdwAccountId;
        DefaultOwnActPayableAccountId = accountingOffice.DefaultOwnActPayableAccountId;
        DefaultPrePayAccountId = accountingOffice.DefaultPrePayAccountId;
        DefaultRetainedEarningsAccountId = accountingOffice.DefaultRetainedEarningsAccountId;
        DefaultInterOfficeAccountId = accountingOffice.DefaultInterOfficeAccountId;
        LogoPath = accountingOffice.LogoPath;
        CheckStockPath = accountingOffice.CheckStockPath;
        CheckHtml = string.IsNullOrWhiteSpace(accountingOffice.CheckHtml) ? "[]" : accountingOffice.CheckHtml;
        CurrentCheckNumber = accountingOffice.CurrentCheckNumber;
        IsActive = accountingOffice.IsActive;
        CreatedOn = accountingOffice.CreatedOn;
        CreatedBy = accountingOffice.CreatedBy;
        ModifiedOn = accountingOffice.ModifiedOn;
        ModifiedBy = accountingOffice.ModifiedBy;
        BankCards = accountingOffice.BankCards.Select(b => new BankCardResponseDto(b)).ToList();
        Banks = accountingOffice.Banks.Select(b => new BankAccountResponseDto(b)).ToList();
    }
}
