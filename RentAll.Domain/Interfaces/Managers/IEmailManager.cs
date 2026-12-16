using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Managers;

public interface IEmailManager
{
    Task<Email> SendEmail(string? sendGridName, Email email);
    Task AlertTicketListeners(Ticket ticket);
    Task SendReservationChangeNotificationAsync(Reservation reservation, bool isNewReservation, bool arrivalDateChanged, bool departureDateChanged);
}
