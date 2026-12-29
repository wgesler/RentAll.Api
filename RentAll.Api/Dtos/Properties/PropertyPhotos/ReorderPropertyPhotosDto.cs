namespace RentAll.Api.Dtos.Properties.PropertyPhotos;

/// <summary>All of a property's photos in their new order (first = order 0).</summary>
public class ReorderPropertyPhotosDto
{
    public Guid PropertyId { get; set; }
    public List<int> PhotoIds { get; set; } = [];

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (PropertyId == Guid.Empty)
            return (false, "Property is required.");
        if (PhotoIds == null || PhotoIds.Count == 0)
            return (false, "At least one photo is required.");
        if (PhotoIds.Any(id => id <= 0))
            return (false, "Please select valid photos.");
        if (PhotoIds.Distinct().Count() != PhotoIds.Count)
            return (false, "Each photo can be listed only once.");

        return (true, null);
    }
}
