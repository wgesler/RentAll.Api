using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Managers;

public interface ITicketManager
{
    Task<ExternalIntakeStatus> CreateExternalTicketAsync(Ticket ticket, string? apiKey);
}
