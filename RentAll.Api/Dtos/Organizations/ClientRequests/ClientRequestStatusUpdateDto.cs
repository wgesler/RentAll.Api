namespace RentAll.Api.Dtos.Organizations.ClientRequests;

/// <summary>Super Admin review: Converted (with the new OrganizationId) or Declined, or back to New.</summary>
public class ClientRequestStatusUpdateDto
{
    public int ClientRequestStatusId { get; set; }
    public Guid? OrganizationId { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (!Enum.IsDefined(typeof(ClientRequestStatus), ClientRequestStatusId))
            return (false, "Please select a valid status.");

        if (ClientRequestStatusId == (int)ClientRequestStatus.Converted && (OrganizationId == null || OrganizationId == Guid.Empty))
            return (false, "Organization is required to convert a client request.");

        return (true, null);
    }
}
