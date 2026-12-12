namespace RentAll.Domain.Helpers;

/// <summary>
/// The storage folder for inspection photos: {office}/inspection/{propertyCode}.
/// </summary>
public static class InspectionPhotoScope
{
    public static string Build(string? officeName, string? propertyCode)
    {
        var officeSegment = string.IsNullOrWhiteSpace(officeName) ? "global" : officeName.Trim();
        var propertySegment = string.IsNullOrWhiteSpace(propertyCode) ? "unknown-property" : propertyCode.Trim();
        return $"{officeSegment}/inspection/{propertySegment}";
    }

    /// <summary>
    /// The folder for a photo that is already saved: the inspection folder when its path has "/inspection/" in it,
    /// otherwise just the office folder (older photos).
    /// </summary>
    public static string ForExistingPath(string? officeName, string? propertyCode, string? photoPath)
    {
        if (!string.IsNullOrWhiteSpace(photoPath)
            && photoPath.Contains("/inspection/", StringComparison.OrdinalIgnoreCase))
        {
            return Build(officeName, propertyCode);
        }

        return string.IsNullOrWhiteSpace(officeName) ? "global" : officeName.Trim();
    }
}
