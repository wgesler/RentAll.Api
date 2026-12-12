namespace RentAll.Api.Dtos.Admin;

public sealed class UnmatchedReceiptsResponse
{
    public List<MissingReceiptDto> Receipts { get; set; } = new();
    public List<UnassignedReceiptImageDto> Images { get; set; } = new();
}
