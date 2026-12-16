namespace RentAll.Api.Dtos.Organizations.ClientRequests;

/// <summary>Super Admin review: Converted (with the new OrganizationId) or Declined, or back to New.</summary>
public class ClientRequestStatusUpdateDto
{
    public int ClientRequestStatusId { get; set; }
    public Guid? OrganizationId { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (!Enum.IsDefined(typeof(ClientRequestStatus), ClientRequestStatusId))
            return (false, $"Invalid ClientRequestStatusId value: {ClientRequestStatusId}");

        if (ClientRequestStatusId == (int)ClientRequestStatus.Converted && (OrganizationId == null || OrganizationId == Guid.Empty))
            return (false, "OrganizationId is required when a client request is converted");

        return (true, null);
    }
}
