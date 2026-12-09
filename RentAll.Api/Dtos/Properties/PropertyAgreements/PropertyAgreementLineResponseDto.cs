namespace RentAll.Api.Dtos.Properties.PropertyAgreements;

public class PropertyAgreementLineResponseDto
{
    public int AgreementLineId { get; set; }
    public Guid? PropertyId { get; set; }
    public Guid OrganizationId { get; set; }
    public int? OfficeId { get; set; }
    public string? Title { get; set; }
    public Guid? VendorId { get; set; }
    public string? VendorName { get; set; }
    public int? BankCardId { get; set; }
    public int TermsId { get; set; }
    public string Terms { get; set; } = "Due on receipt";
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal Deposit { get; set; }
    public decimal OneTime { get; set; }
    public decimal Monthly { get; set; }
    public decimal Daily { get; set; }
    public int CurrencyId { get; set; }
    public int? ChartOfAccountId { get; set; }
    public bool IsRent { get; set; }
    public int ReceiptTypeId { get; set; }
    public string? Notes { get; set; }

    public PropertyAgreementLineResponseDto(AgreementLine model)
    {
        AgreementLineId = model.AgreementLineId;
        PropertyId = model.AgreementId;
        OrganizationId = model.OrganizationId;
        OfficeId = model.OfficeId;
        Title = model.Title;
        VendorId = model.VendorId;
        VendorName = model.VendorName;
        BankCardId = model.BankCardId;
        TermsId = model.TermsId;
        Terms = string.IsNullOrWhiteSpace(model.Terms) ? "Due on receipt" : model.Terms;
        StartDate = model.StartDate;
        EndDate = model.EndDate;
        Deposit = model.Deposit;
        OneTime = model.OneTime;
        Monthly = model.Monthly;
        Daily = model.Daily;
        CurrencyId = model.CurrencyId;
        ChartOfAccountId = model.ChartOfAccountId;
        IsRent = model.IsRent;
        ReceiptTypeId = model.ReceiptTypeId;
        Notes = model.Notes;
    }
}
