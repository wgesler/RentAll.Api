namespace RentAll.Domain.Models.Properties;

/// <summary>
/// Who sent the photos and for which property: used on the photo import and its upload log rows.
/// </summary>
public class ExternalPhotoKeys
{
    public Guid OrganizationId { get; init; }
    public int OfficeId { get; init; }
    public Guid VendorId { get; init; }
    public string PropertyCode { get; init; } = string.Empty;
}
