using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

public class ReservationManager : IReservationManager
{
    private readonly IReservationRepository _reservationRepository;

    public ReservationManager(IReservationRepository reservationRepository)
    {
        _reservationRepository = reservationRepository;
    }

    #region Reservation Payments
    public async Task<(bool IsValid, string? ErrorMessage)> ValidateReservationPaymentAsync(Reservation reservation, DateOnly startDate, DateOnly endDate, int? excludeReservationPaymentId = null)
    {
        var windowValidation = ValidateReservationPaymentWindow(reservation, startDate, endDate);
        if (!windowValidation.IsValid)
            return windowValidation;

        var payments = await _reservationRepository.GetReservationPaymentsByReservationIdAsync(reservation.OrganizationId, reservation.ReservationId);
        return ValidateReservationPaymentOverlap(payments, startDate, endDate, excludeReservationPaymentId);
    }

    public async Task<IEnumerable<ReservationPayment>> ApplyReservationRentChangeAsync(Reservation reservation, decimal newAmount, DateOnly effectiveDate, Guid modifiedBy)
    {
        var billingStart = ReservationBillingDates.ResolveBillingArrivalDate(reservation);
        var billingEnd = ReservationBillingDates.ResolveBillingDepartureDate(reservation);

        if (effectiveDate < billingStart || effectiveDate > billingEnd)
            throw new InvalidOperationException("Effective date must fall within the reservation billing period.");

        var existing = (await _reservationRepository.GetReservationPaymentsByReservationIdAsync(reservation.OrganizationId, reservation.ReservationId))
            .OrderBy(p => p.StartDate)
            .ThenBy(p => p.ReservationPaymentId)
            .ToList();

        if (existing.Count > 0)
        {
            var current = existing.FirstOrDefault(p => p.StartDate <= effectiveDate && p.EndDate >= effectiveDate);
            if (current == null)
                throw new InvalidOperationException("No payment record covers the effective date.");

            if (effectiveDate > current.StartDate)
            {
                current.EndDate = effectiveDate.AddDays(-1);
                current.ModifiedBy = modifiedBy;
                await _reservationRepository.UpdateReservationPaymentByIdAsync(current);
            }
            else
            {
                await _reservationRepository.DeleteReservationPaymentByIdAsync(current.ReservationPaymentId, reservation.OrganizationId);
            }

            foreach (var futurePayment in existing.Where(p => p.StartDate > effectiveDate).ToList())
            {
                await _reservationRepository.DeleteReservationPaymentByIdAsync(futurePayment.ReservationPaymentId, reservation.OrganizationId);
            }
        }

        await _reservationRepository.CreateReservationPaymentAsync(new ReservationPayment
        {
            OrganizationId = reservation.OrganizationId,
            ReservationId = reservation.ReservationId,
            Amount = newAmount,
            StartDate = effectiveDate,
            EndDate = billingEnd,
            CreatedBy = modifiedBy,
            ModifiedBy = modifiedBy
        });

        return await _reservationRepository.GetReservationPaymentsByReservationIdAsync(reservation.OrganizationId, reservation.ReservationId);
    }
    #endregion

    #region Reservation Payment Rules
    private static (bool IsValid, string? ErrorMessage) ValidateReservationPaymentWindow(Reservation reservation, DateOnly startDate, DateOnly endDate)
    {
        var billingStart = ReservationBillingDates.ResolveBillingArrivalDate(reservation);
        var billingEnd = ReservationBillingDates.ResolveBillingDepartureDate(reservation);

        if (startDate > endDate)
            return (false, "StartDate must be on or before EndDate");

        if (startDate < billingStart || endDate > billingEnd)
            return (false, "Payment dates must fall within the reservation billing period.");

        return (true, null);
    }

    private static (bool IsValid, string? ErrorMessage) ValidateReservationPaymentOverlap(IEnumerable<ReservationPayment> payments, DateOnly startDate, DateOnly endDate, int? excludeReservationPaymentId)
    {
        foreach (var payment in payments)
        {
            if (excludeReservationPaymentId.HasValue && payment.ReservationPaymentId == excludeReservationPaymentId.Value)
                continue;

            if (startDate <= payment.EndDate && payment.StartDate <= endDate)
                return (false, "Payment dates cannot overlap another payment record for this reservation.");
        }

        return (true, null);
    }
    #endregion
}
