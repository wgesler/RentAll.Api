using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

public class ReservationManager : IReservationManager
{
    private readonly IReservationRepository _reservationRepository;
    private readonly IAccountingManager _accountingManager;

    public ReservationManager(IReservationRepository reservationRepository, IAccountingManager accountingManager)
    {
        _reservationRepository = reservationRepository;
        _accountingManager = accountingManager;
    }

    #region Update
    /// <summary>
    /// Saves the reservation. When the update makes an active reservation inactive, Accounting must allow it first
    /// (throws InvalidOperationException with the reason when blocked). The invoice counter always comes from the saved reservation.
    /// </summary>
    public async Task<Reservation> UpdateReservationAsync(Reservation reservation, Reservation existingReservation)
    {
        if (existingReservation.IsActive && !reservation.IsActive)
            await _accountingManager.ValidateReservationDeactivationAllowedAsync(existingReservation.OrganizationId, existingReservation.ReservationId);
        reservation.CurrentInvoiceNo = existingReservation.CurrentInvoiceNo;
        return await _reservationRepository.UpdateByIdAsync(reservation);
    }
    #endregion

    #region Delete
    /// <summary>
    /// Accounting removes the reservation's invoices first (throws InvalidOperationException when it can't), then the reservation is deleted.
    /// </summary>
    public async Task DeleteReservationAsync(Guid organizationId, Guid reservationId, Guid currentUser)
    {
        await _accountingManager.DeleteInvoicesByReservationIdAsync(organizationId, reservationId, currentUser);
        await _reservationRepository.DeleteReservationByIdAsync(reservationId, organizationId);
    }
    #endregion

    #region Active State
    /// <summary>
    /// Makes the reservation (and its invoices) inactive. Accounting decides whether that is allowed (deposit returned, no unpaid invoices);
    /// when blocked it throws InvalidOperationException with the reason.
    /// </summary>
    public async Task<ReservationActiveStateResult> DeactivateReservationAsync(Guid organizationId, Guid reservationId, Guid modifiedBy)
    {
        await _accountingManager.ValidateReservationDeactivationAllowedAsync(organizationId, reservationId);
        return await _reservationRepository.SetReservationActiveStateAsync(organizationId, reservationId, isActive: false, modifiedBy);
    }
    #endregion

    #region Rent History
    public async Task<(bool IsValid, string? ErrorMessage)> ValidateRentHistoryAsync(Reservation reservation, DateOnly startDate, DateOnly endDate, int? excludeRentHistoryId = null)
    {
        var windowValidation = ValidateRentHistoryWindow(reservation, startDate, endDate);
        if (!windowValidation.IsValid)
            return windowValidation;

        var rentHistories = await _reservationRepository.GetRentHistoryByReservationIdAsync(reservation.OrganizationId, reservation.ReservationId);
        return ValidateRentHistoryOverlap(rentHistories, startDate, endDate, excludeRentHistoryId);
    }

    public async Task<IEnumerable<RentHistory>> ApplyReservationRentChangeAsync(Reservation reservation, decimal newAmount, DateOnly effectiveDate, Guid modifiedBy)
    {
        var billingStart = ReservationBillingDates.ResolveBillingArrivalDate(reservation);
        var billingEnd = ReservationBillingDates.ResolveBillingDepartureDate(reservation);

        if (effectiveDate < billingStart || effectiveDate > billingEnd)
            throw new InvalidOperationException("Effective date must fall within the reservation billing period.");

        var existing = (await _reservationRepository.GetRentHistoryByReservationIdAsync(reservation.OrganizationId, reservation.ReservationId))
            .OrderBy(p => p.StartDate)
            .ThenBy(p => p.RentHistoryId)
            .ToList();

        if (existing.Count > 0)
        {
            var current = existing.FirstOrDefault(p => p.StartDate <= effectiveDate && p.EndDate >= effectiveDate);
            if (current == null)
                throw new InvalidOperationException("No rent history record covers the effective date.");

            if (effectiveDate > current.StartDate)
            {
                current.EndDate = effectiveDate.AddDays(-1);
                current.ModifiedBy = modifiedBy;
                await _reservationRepository.UpdateRentHistoryByIdAsync(current);
            }
            else
            {
                await _reservationRepository.DeleteRentHistoryByIdAsync(current.RentHistoryId, reservation.OrganizationId);
            }

            foreach (var futureRentHistory in existing.Where(p => p.StartDate > effectiveDate).ToList())
            {
                await _reservationRepository.DeleteRentHistoryByIdAsync(futureRentHistory.RentHistoryId, reservation.OrganizationId);
            }
        }

        await _reservationRepository.CreateRentHistoryAsync(new RentHistory
        {
            OrganizationId = reservation.OrganizationId,
            ReservationId = reservation.ReservationId,
            Amount = newAmount,
            StartDate = effectiveDate,
            EndDate = billingEnd,
            CreatedBy = modifiedBy,
            ModifiedBy = modifiedBy
        });

        return await _reservationRepository.GetRentHistoryByReservationIdAsync(reservation.OrganizationId, reservation.ReservationId);
    }
    #endregion

    #region Rent History Rules
    private static (bool IsValid, string? ErrorMessage) ValidateRentHistoryWindow(Reservation reservation, DateOnly startDate, DateOnly endDate)
    {
        var billingStart = ReservationBillingDates.ResolveBillingArrivalDate(reservation);
        var billingEnd = ReservationBillingDates.ResolveBillingDepartureDate(reservation);

        if (startDate > endDate)
            return (false, "StartDate must be on or before EndDate");

        if (startDate < billingStart || endDate > billingEnd)
            return (false, "Rent dates must fall within the reservation billing period.");

        return (true, null);
    }

    private static (bool IsValid, string? ErrorMessage) ValidateRentHistoryOverlap(IEnumerable<RentHistory> rentHistories, DateOnly startDate, DateOnly endDate, int? excludeRentHistoryId)
    {
        foreach (var rentHistory in rentHistories)
        {
            if (excludeRentHistoryId.HasValue && rentHistory.RentHistoryId == excludeRentHistoryId.Value)
                continue;

            if (startDate <= rentHistory.EndDate && rentHistory.StartDate <= endDate)
                return (false, "Rent dates cannot overlap another rent history record for this reservation.");
        }

        return (true, null);
    }
    #endregion
}
