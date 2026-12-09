using RentAll.Domain.Enums;

namespace RentAll.Domain.Models;

public class AgreementLine
{
    public int AgreementLineId { get; set; }
    public Guid? AgreementId { get; set; }
    public Guid OrganizationId { get; set; }
    public int? OfficeId { get; set; }
    public string? Title { get; set; }
    public Guid? VendorId { get; set; }
    public string? VendorName { get; set; }
    public int? BankCardId { get; set; }
    public int TermsId { get; set; }
    public string? Terms { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal Deposit { get; set; }
    public decimal OneTime { get; set; }
    public decimal Monthly { get; set; }
    public decimal Daily { get; set; }
    public int CurrencyId { get; set; }
    public int? ChartOfAccountId { get; set; }
    public bool IsRent { get; set; }
    public int ReceiptTypeId { get; set; } = (int)ReceiptType.Company;
    public string? Notes { get; set; }
}
