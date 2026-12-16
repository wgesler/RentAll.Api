using RentAll.Domain.Enums;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Common;

namespace RentAll.Domain.Interfaces.Managers;

public interface IClientRequestManager
{
    Task<(ClientRequest ClientRequest, bool NotificationSent)> SubmitClientRequestAsync(ClientRequest clientRequest, FileDetails? logo, string? notificationEmail);
    Task<IReadOnlyList<ClientRequest>> GetClientRequestsAsync();
    Task<ClientRequest?> GetClientRequestByIdAsync(Guid clientRequestId);
    Task<ClientRequest?> UpdateClientRequestAsync(ClientRequest clientRequest, FileDetails? logo, Guid currentUser);
    Task<ClientRequest?> UpdateClientRequestStatusAsync(Guid clientRequestId, ClientRequestStatus clientRequestStatus, Guid? organizationId, Guid currentUser);
}
