namespace RentAll.Api.Dtos.Admin;

public sealed class MatchReceiptFileDto
{
    public Guid OrganizationId { get; set; }
    public Guid ReceiptId { get; set; }
    public string SourcePath { get; set; } = string.Empty;

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (ReceiptId == Guid.Empty || string.IsNullOrWhiteSpace(SourcePath))
            return (false, "Receipt and file are required.");

        return (true, null);
    }
}
