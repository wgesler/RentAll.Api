using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

public class ReservationManager : IReservationManager
{
    private readonly IReservationRepository _reservationRepository;
    private readonly IPropertyRepository _propertyRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IAccountingManager _accountingManager;
    private readonly IOrganizationManager _organizationManager;

    public ReservationManager(IReservationRepository reservationRepository, IPropertyRepository propertyRepository, IOrganizationRepository organizationRepository, IAccountingManager accountingManager, IOrganizationManager organizationManager)
    {
        _reservationRepository = reservationRepository;
        _propertyRepository = propertyRepository;
        _organizationRepository = organizationRepository;
        _accountingManager = accountingManager;
        _organizationManager = organizationManager;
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
                throw new InvalidOperationException("There is no rent history for the effective date. Please review the rent history dates.");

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
            return (false, "Start date must be on or before the end date.");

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

    #region External Reservations
    /// <summary>
    /// The property the partner named, the reservation it already sent with this externalRefNo (if any), and whether the stay fits:
    /// inside the property's available dates and not overlapping another reservation. ErrorMessage is set when it can't go ahead.
    /// </summary>
    public async Task<(Property? Property, Reservation? Existing, string? ErrorMessage)> GetExternalReservationTargetAsync(Guid organizationId, string propertyCode, string externalRefNo, DateOnly arrival, DateOnly departure)
    {
        var property = await _propertyRepository.GetPropertyByCodeAsync(propertyCode.Trim(), organizationId);
        if (property == null)
            return (null, null, $"Property '{propertyCode.Trim()}' was not found.");

        var existing = await _reservationRepository.GetReservationByPropertyCodeAndExternalRefNoAsync(organizationId, property.PropertyCode, externalRefNo.Trim());

        var stayError = await ValidateExternalReservationStayAsync(property, arrival, departure, existing?.ReservationId);
        if (stayError != null)
            return (null, null, stayError);

        return (property, existing, null);
    }

    /// <summary>
    /// Owner reservations have no agent. Every other reservation needs an agentCode that belongs to the organization.
    /// </summary>
    public async Task<(bool Success, Guid? AgentId, string? ErrorMessage)> ResolveExternalAgentAsync(Guid organizationId, int? reservationTypeId, string? agentCode)
    {
        if (reservationTypeId == (int)ReservationType.Owner)
            return (true, null, null);

        if (!string.IsNullOrWhiteSpace(agentCode))
        {
            var agent = await _organizationRepository.GetAgentByCodeAsync(agentCode.Trim(), organizationId);
            return agent == null ? (false, null, $"agentCode '{agentCode.Trim()}' was not found.") : (true, agent.AgentId, null);
        }

        return (false, null, "agentCode is required.");
    }

    /// <summary>
    /// Gives the new reservation its reservation code, then saves it.
    /// </summary>
    public async Task<Reservation> CreateExternalReservationAsync(Reservation reservation)
    {
        reservation.ReservationCode = await _organizationManager.GenerateEntityCodeAsync(reservation.OrganizationId, EntityType.Reservation);
        return await _reservationRepository.CreateAsync(reservation);
    }

    private async Task<string?> ValidateExternalReservationStayAsync(Property property, DateOnly arrival, DateOnly departure, Guid? excludeReservationId)
    {
        if (property.AvailableFrom.HasValue && arrival < property.AvailableFrom.Value)
            return $"This property is not available until {property.AvailableFrom.Value:M'/'d'/'yyyy}.";

        if (property.AvailableUntil.HasValue && departure > property.AvailableUntil.Value)
            return $"This property is not available after {property.AvailableUntil.Value:M'/'d'/'yyyy}.";

        var reservations = await _reservationRepository.GetReservationListByPropertyIdAsync(property.PropertyId, property.OrganizationId);
        var conflict = reservations.FirstOrDefault(reservation => reservation.ReservationId != excludeReservationId && arrival < reservation.DepartureDate && departure > reservation.ArrivalDate);
        if (conflict == null)
            return null;

        var reservationCode = string.IsNullOrWhiteSpace(conflict.ReservationCode) ? conflict.ReservationId.ToString() : conflict.ReservationCode;
        return $"The selected dates overlap with an existing reservation {reservationCode}.";
    }
    #endregion
}
