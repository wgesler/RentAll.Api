namespace RentAll.Api.Dtos.Admin;

public sealed class UnassignedReceiptImageDto
{
    public string Path { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string? DataUrl { get; set; }
}
