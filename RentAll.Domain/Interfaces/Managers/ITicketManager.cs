using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Managers;

public interface ITicketManager
{
    Task<ExternalIntakeStatus> CreateExternalTicketAsync(Ticket ticket, string? apiKey);
    Task SyncTicketImagesAsync(Guid organizationId, Guid ticketId, int officeId, string? description, IEnumerable<string?> notes, Guid currentUser);
}
