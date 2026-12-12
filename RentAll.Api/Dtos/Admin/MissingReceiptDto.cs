namespace RentAll.Api.Dtos.Admin;

public sealed class MissingReceiptDto
{
    public Guid ReceiptId { get; set; }
    public int OfficeId { get; set; }
    public string OfficeName { get; set; } = string.Empty;
    public string ReceiptCode { get; set; } = string.Empty;
    public DateOnly ReceiptDate { get; set; }
    public decimal Amount { get; set; }
    public string? VendorName { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ReceiptPath { get; set; }
}
