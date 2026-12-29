namespace RentAll.Api.Dtos.Contacts;

public class AppendPropertyCodeToContactsDto
{
    public List<Guid> ContactIds { get; set; } = new();
    public string PropertyCode { get; set; } = string.Empty;

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (ContactIds == null || ContactIds.Count == 0)
            return (false, "At least one contact is required.");

        if (ContactIds.Any(contactId => contactId == Guid.Empty))
            return (false, "Please select valid contacts.");

        if (string.IsNullOrWhiteSpace(PropertyCode))
            return (false, "Property code is required.");

        return (true, null);
    }
}
