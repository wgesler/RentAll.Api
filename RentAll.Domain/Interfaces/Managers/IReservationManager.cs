using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Managers;

public interface IReservationManager
{
    Task<(bool IsValid, string? ErrorMessage)> ValidateReservationPaymentAsync(Reservation reservation, DateOnly startDate, DateOnly endDate, int? excludeReservationPaymentId = null);
    Task<IEnumerable<ReservationPayment>> ApplyReservationRentChangeAsync(Reservation reservation, decimal newAmount, DateOnly effectiveDate, Guid modifiedBy);
}
