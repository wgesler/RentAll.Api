namespace RentAll.Domain.Helpers;

/// <summary>
/// The storage folder for a property's listing photos: {office}/listings/{propertyCode}.
/// </summary>
public static class ListingPhotoScope
{
    public static string Build(string? officeName, string? propertyCode)
    {
        var normalizedOffice = string.IsNullOrWhiteSpace(officeName) ? "global" : officeName.Trim();
        var normalizedCode = string.IsNullOrWhiteSpace(propertyCode) ? "unknown-property" : propertyCode.Trim();
        return $"{normalizedOffice}/listings/{normalizedCode}";
    }
}
