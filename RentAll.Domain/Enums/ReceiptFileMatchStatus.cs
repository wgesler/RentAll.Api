namespace RentAll.Domain.Enums;

/// <summary>
/// Result of matching a stored file to a receipt (admin receipt matching). The controller turns each one into its response.
/// </summary>
public enum ReceiptFileMatchStatus
{
    Matched = 0,
    ReceiptNotFound = 1,
    FileNotFound = 2,
    PathNotSaved = 3
}
