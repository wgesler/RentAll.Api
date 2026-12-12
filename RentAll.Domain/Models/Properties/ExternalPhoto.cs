namespace RentAll.Domain.Models.Properties;

/// <summary>
/// A photo a partner wants on the property: its URL and position.
/// </summary>
public class ExternalPhoto
{
    public string Url { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

/// <summary>
/// A photo import that was queued for download.
/// </summary>
public class PropertyPhotoImportQueued
{
    public Guid ImportId { get; set; }
    public string PropertyCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int PhotoCount { get; set; }
}
