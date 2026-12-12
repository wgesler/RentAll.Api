using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Managers;

public interface IReservationManager
{
    Task<(bool IsValid, string? ErrorMessage)> ValidateRentHistoryAsync(Reservation reservation, DateOnly startDate, DateOnly endDate, int? excludeRentHistoryId = null);
    Task<IEnumerable<RentHistory>> ApplyReservationRentChangeAsync(Reservation reservation, decimal newAmount, DateOnly effectiveDate, Guid modifiedBy);
    Task<Reservation> UpdateReservationAsync(Reservation reservation, Reservation existingReservation);
    Task<ReservationActiveStateResult> DeactivateReservationAsync(Guid organizationId, Guid reservationId, Guid modifiedBy);
    Task DeleteReservationAsync(Guid organizationId, Guid reservationId, Guid currentUser);
}
