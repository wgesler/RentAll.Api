using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Organizations.Accounting;

public class UpdateAccountingOfficeDto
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
    /// <summary>The Number merchant ID for this office (sent as MerchID). Required when PaymentIntegrationTypeId is Number.</summary>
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
    public int CurrentCheckNumber { get; set; } = 1;
    public string? CheckHtml { get; set; }
    public FileDetails? FileDetails { get; set; }
    public bool IsActive { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid(bool requireBankInformation = true)
    {
        if (OrganizationId == Guid.Empty)
            return (false, "OrganizationId is required");

        if (OfficeId <= 0)
            return (false, "OfficeId is required");

        if (string.IsNullOrWhiteSpace(Name))
            return (false, "Name is required");

        if (string.IsNullOrWhiteSpace(Address1))
            return (false, "Address1 is required");

        if (string.IsNullOrWhiteSpace(City))
            return (false, "City is required");

        if (string.IsNullOrWhiteSpace(State))
            return (false, "State is required");

        if (string.IsNullOrWhiteSpace(Zip))
            return (false, "Zip is required");

        if (string.IsNullOrWhiteSpace(Phone))
            return (false, "Phone is required");

        if (requireBankInformation && string.IsNullOrWhiteSpace(BankName))
            return (false, "BankName is required");

        if (requireBankInformation && string.IsNullOrWhiteSpace(BankRouting))
            return (false, "BankRouting is required");

        if (requireBankInformation && string.IsNullOrWhiteSpace(AccountNo) && string.IsNullOrWhiteSpace(AccountNoLastFour))
            return (false, "AccountNo is required");

        if (requireBankInformation && string.IsNullOrWhiteSpace(BankSwiftCode))
            return (false, "BankSwiftCode is required");

        if (requireBankInformation && string.IsNullOrWhiteSpace(BankAddress))
            return (false, "BankAddress is required");

        if (requireBankInformation && string.IsNullOrWhiteSpace(BankPhone))
            return (false, "BankPhone is required");

        if (string.IsNullOrWhiteSpace(Email))
            return (false, "Email is required");

        if (StartMonth < 1 || StartMonth > 12)
            return (false, "StartMonth must be between 1 and 12");

        var startYearCheck = AccountingOfficeYearRules.ValidateYear(StartYear, nameof(StartYear));
        if (!startYearCheck.IsValid)
            return startYearCheck;

        if (InvoiceStartMonth < 1 || InvoiceStartMonth > 12)
            return (false, "InvoiceStartMonth must be between 1 and 12");

        var invoiceStartYearCheck = AccountingOfficeYearRules.ValidateYear(InvoiceStartYear, nameof(InvoiceStartYear));
        if (!invoiceStartYearCheck.IsValid)
            return invoiceStartYearCheck;

        if (YearEndMonth < 1 || YearEndMonth > 12)
            return (false, "YearEndMonth must be between 1 and 12");

        if (YearEndDay < 1 || YearEndDay > 31)
            return (false, "YearEndDay must be between 1 and 31");

        var maxDay = DateTime.DaysInMonth(2024, YearEndMonth);
        if (YearEndDay > maxDay)
            return (false, $"YearEndDay must be between 1 and {maxDay} for month {YearEndMonth:00}");

        if (SoftClosedMonth < 1 || SoftClosedMonth > 12)
            return (false, "SoftClosedMonth must be between 1 and 12");

        var softClosedYearCheck = AccountingOfficeYearRules.ValidateYear(SoftClosedYear, nameof(SoftClosedYear));
        if (!softClosedYearCheck.IsValid)
            return softClosedYearCheck;

        if (HardClosedMonth < 1 || HardClosedMonth > 12)
            return (false, "HardClosedMonth must be between 1 and 12");

        var hardClosedYearCheck = AccountingOfficeYearRules.ValidateYear(HardClosedYear, nameof(HardClosedYear));
        if (!hardClosedYearCheck.IsValid)
            return hardClosedYearCheck;

        if (!Enum.IsDefined(typeof(PaymentIntegrationType), PaymentIntegrationTypeId))
            return (false, $"PaymentIntegrationTypeId must be 0=None, 1=Number, or 2=Stripe. Received {PaymentIntegrationTypeId}.");

        if (PaymentIntegrationTypeId == (int)PaymentIntegrationType.Number && MerchId is not > 0)
            return (false, "Merchant ID is required when Payment Integration is Number");

        return (true, null);
    }

    public AccountingOffice ToModel(Guid currentUser)
    {
        return new AccountingOffice
        {
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            Name = Name,
            Address1 = Address1,
            Address2 = Address2,
            Suite = Suite,
            City = City,
            State = State,
            Zip = Zip,
            Phone = Phone,
            Fax = Fax,
            Email = Email,
            Website = Website,
            BankName = string.IsNullOrWhiteSpace(BankName) ? null : BankName,
            BankRouting = string.IsNullOrWhiteSpace(BankRouting) ? null : BankRouting,
            BankSwiftCode = string.IsNullOrWhiteSpace(BankSwiftCode) ? null : BankSwiftCode,
            BankAddress = string.IsNullOrWhiteSpace(BankAddress) ? null : BankAddress,
            BankPhone = string.IsNullOrWhiteSpace(BankPhone) ? null : BankPhone,
            AccountNo = string.IsNullOrWhiteSpace(AccountNo) ? null : AccountNo,
            AccountNoLastFour = string.IsNullOrWhiteSpace(AccountNoLastFour) ? null : AccountNoLastFour,
            AccountChartOfAccountId = AccountChartOfAccountId,
            StartMonth = StartMonth,
            StartYear = StartYear,
            InvoiceStartMonth = InvoiceStartMonth,
            InvoiceStartYear = InvoiceStartYear,
            YearEndMonth = YearEndMonth,
            YearEndDay = YearEndDay,
            SoftClosedMonth = SoftClosedMonth,
            SoftClosedYear = SoftClosedYear,
            HardClosedMonth = HardClosedMonth,
            HardClosedYear = HardClosedYear,
            WorkOrderNo = WorkOrderNo,
            PaymentIntegrationTypeId = PaymentIntegrationTypeId,
            MerchId = MerchId,
            VisaFeePercentage = VisaFeePercentage,
            McFeePercentage = McFeePercentage,
            AmexFeePercentage = AmexFeePercentage,
            DiscoverFeePercentage = DiscoverFeePercentage,
            DinersFeePercentage = DinersFeePercentage,
            AchDebitFee = AchDebitFee,
            DefaultTenantIncAccountId = DefaultTenantIncAccountId,
            DefaultTenantExpAccountId = DefaultTenantExpAccountId,
            DefaultOwnerIncAccountId = DefaultOwnerIncAccountId,
            DefaultOwnerExpAccountId = DefaultOwnerExpAccountId,
            DefaultCompanyExpAccountId = DefaultCompanyExpAccountId,
            DefaultPmUtilityIncAccountId = DefaultPmUtilityIncAccountId,
            DefaultLaborIncAccountId = DefaultLaborIncAccountId,
            DefaultLinenTowelIncAccountId = DefaultLinenTowelIncAccountId,
            DefaultDepartureIncAccountId = DefaultDepartureIncAccountId,
            DefaultDepartureExpAccountId = DefaultDepartureExpAccountId,
            DefaultBankAccountId = DefaultBankAccountId,
            DefaultActRcvableAccountId = DefaultActRcvableAccountId,
            DefaultActPayableAccountId = DefaultActPayableAccountId,
            DefaultUndepFundsAccountId = DefaultUndepFundsAccountId,
            DefaultEscrowDepositAccountId = DefaultEscrowDepositAccountId,
            DefaultEscrowOwnersAccountId = DefaultEscrowOwnersAccountId,
            DefaultEscrowSecDepAccountId = DefaultEscrowSecDepAccountId,
            DefaultEscrowSdwAccountId = DefaultEscrowSdwAccountId,
            DefaultOwnActPayableAccountId = DefaultOwnActPayableAccountId,
            DefaultPrePayAccountId = DefaultPrePayAccountId,
            DefaultRetainedEarningsAccountId = DefaultRetainedEarningsAccountId,
            DefaultInterOfficeAccountId = DefaultInterOfficeAccountId,
            LogoPath = LogoPath, // Will be updated by controller if FileDetails provided
            CurrentCheckNumber = CurrentCheckNumber,
            CheckHtml = string.IsNullOrWhiteSpace(CheckHtml) ? "[]" : CheckHtml.Trim(),
            IsActive = IsActive,
            ModifiedBy = currentUser
        };
    }
}
