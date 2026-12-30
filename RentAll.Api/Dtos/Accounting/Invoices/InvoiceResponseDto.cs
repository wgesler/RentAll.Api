using RentAll.Api.Dtos.Accounting.LedgerLines;

namespace RentAll.Api.Dtos.Accounting.Invoices;

public class InvoiceResponseDto
{
    public Guid InvoiceId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public string OfficeName { get; set; } = string.Empty;
    public string InvoiceCode { get; set; } = string.Empty;
    public Guid? ReservationId { get; set; }
    public string? ReservationCode { get; set; }
    public Guid? PropertyId { get; set; }
    public string? PropertyCode { get; set; }
    public Guid? ContactId { get; set; }
    public string? ContactName { get; set; }
    public string? TenantName { get; set; }
    public Guid? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public string? ResponsibleParty { get; set; }
    public DateOnly InvoiceDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly AccountingPeriod { get; set; }
    public string? InvoicePeriod { get; set; }
    public int? PostingStatusId { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public int CurrencyId { get; set; }
    public decimal? ExchangeRate { get; set; }
    public DateOnly? ExchangeRateDate { get; set; }
    public DateTimeOffset? ExchangeRateRetrievedOn { get; set; }
    public string? Notes { get; set; }
    public int InvoiceKindId { get; set; }
    public bool IsActive { get; set; }
    public List<LedgerLineResponseDto> LedgerLines { get; set; } = new List<LedgerLineResponseDto>();
    public int? BilledId { get; set; }
    public bool? BilledIgnore { get; set; }
    public int? BilledDaysStayed { get; set; }
    public int? BilledDaysBilled { get; set; }
    public DateOnly? BilledMonthStart { get; set; }
    public DateOnly? BilledMonthEnd { get; set; }
    public DateOnly? BilledPeriodStart { get; set; }
    public DateOnly? BilledPeriodEnd { get; set; }
    public DateOnly? BilledStartDate { get; set; }
    public DateOnly? BilledEndDate { get; set; }
    public string? BilledRentalFeeLines { get; set; }
    public bool ReferralBillCreated { get; set; }
    public bool ReferralVendorCreated { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }

    public InvoiceResponseDto(Invoice invoice)
    {
        InvoiceId = invoice.InvoiceId;
        OrganizationId = invoice.OrganizationId;
        OfficeId = invoice.OfficeId;
        OfficeName = invoice.OfficeName;
        InvoiceCode = invoice.InvoiceCode;
        ReservationId = invoice.ReservationId;
        ReservationCode = invoice.ReservationCode;
        PropertyId = invoice.PropertyId;
        PropertyCode = invoice.PropertyCode;
        ContactId = invoice.ContactId;
        ContactName = invoice.ContactName;
        TenantName = invoice.TenantName;
        CompanyId = invoice.CompanyId;
        CompanyName = invoice.CompanyName;
        ResponsibleParty = invoice.ResponsibleParty;
        InvoiceDate = invoice.InvoiceDate;
        DueDate = invoice.DueDate;
        AccountingPeriod = invoice.AccountingPeriod;
        InvoicePeriod = invoice.InvoicePeriod;
        PostingStatusId = invoice.PostingStatusId;
        TotalAmount = invoice.TotalAmount;
        PaidAmount = invoice.PaidAmount;
        CurrencyId = invoice.CurrencyId;
        ExchangeRate = invoice.ExchangeRate;
        ExchangeRateDate = invoice.ExchangeRateDate;
        ExchangeRateRetrievedOn = invoice.ExchangeRateRetrievedOn;
        Notes = invoice.Notes;
        InvoiceKindId = invoice.InvoiceKindId;
        LedgerLines = (invoice.LedgerLines ?? []).Select(l => new LedgerLineResponseDto(l)).ToList();
        BilledId = invoice.BilledId;
        BilledIgnore = invoice.BilledIgnore;
        BilledDaysStayed = invoice.BilledDaysStayed;
        BilledDaysBilled = invoice.BilledDaysBilled;
        BilledMonthStart = invoice.BilledMonthStart;
        BilledMonthEnd = invoice.BilledMonthEnd;
        BilledPeriodStart = invoice.BilledPeriodStart;
        BilledPeriodEnd = invoice.BilledPeriodEnd;
        BilledStartDate = invoice.BilledStartDate;
        BilledEndDate = invoice.BilledEndDate;
        BilledRentalFeeLines = invoice.BilledRentalFeeLines;
        ReferralBillCreated = invoice.ReferralBillCreated;
        ReferralVendorCreated = invoice.ReferralVendorCreated;
        IsActive = invoice.IsActive;
        CreatedOn = invoice.CreatedOn;
        CreatedBy = invoice.CreatedBy;
        ModifiedOn = invoice.ModifiedOn;
        ModifiedBy = invoice.ModifiedBy;
    }
}
