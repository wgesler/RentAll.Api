namespace RentAll.Api.Dtos.Organizations.ClientRequests;

/// <summary>Super Admin corrections to a Get Started request: the same fields and rules as the form. Send Logo only when it is new.</summary>
public class ClientRequestUpdateDto : ClientRequestCreateDto
{
    public ClientRequest ToModel(Guid clientRequestId)
    {
        var clientRequest = ToModel();
        clientRequest.ClientRequestId = clientRequestId;
        return clientRequest;
    }
}
