namespace RentAll.Api.Dtos.Contacts;

public sealed class EncryptStoredAccountNumbersRequestDto
{
    public Guid OrganizationId { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        return (true, null);
    }
}
