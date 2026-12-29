namespace RentAll.Api.Dtos.Common;

public class CalendarUrlRequestDto
{
    public Guid PropertyId { get; set; }
    public Guid OrganizationId { get; set; }
    public string Token { get; set; } = string.Empty;

    public (bool IsValid, string? ErrorMessage) IsValid(Guid routePropertyId)
    {
        // Route id is the canonical property reference for this endpoint.
        if (routePropertyId == Guid.Empty)
            return (false, "Property is required.");

        if (PropertyId != Guid.Empty && PropertyId != routePropertyId)
            return (false, "Please select a valid property.");

        PropertyId = routePropertyId;

        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (string.IsNullOrWhiteSpace(Token))
            return (false, "This link is not valid.");

        return (true, null);
    }
}
