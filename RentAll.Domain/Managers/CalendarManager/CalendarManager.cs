using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;

namespace RentAll.Domain.Managers;

public class CalendarManager : ICalendarManager
{
    private readonly ICalendarService _calendarService;
    private readonly IPropertyRepository _propertyRepository;
    private readonly IReservationRepository _reservationRepository;

    public CalendarManager(
        ICalendarService calendarService,
        IPropertyRepository propertyRepository,
        IReservationRepository reservationRepository)
    {
        _calendarService = calendarService;
        _propertyRepository = propertyRepository;
        _reservationRepository = reservationRepository;
    }

    public string GeneratePropertyCalendarSubscriptionUrl(Guid propertyId, Guid organizationId, string baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new ArgumentException("Base URL is required", nameof(baseUrl));

        var token = _calendarService.GeneratePropertyCalendarToken(propertyId, organizationId);

        return $"{baseUrl}/api/common/calendar/property/{propertyId}.ics?organizationId={organizationId}&token={token}";
    }

    public async Task<string?> BuildPropertyCalendarFeedAsync(Guid propertyId, Guid organizationId, string token)
    {
        if (!_calendarService.IsValidPropertyCalendarToken(propertyId, organizationId, token))
            return null;

        // A property that has moved to another company must fail here: an empty calendar would tell the outside site that every day is open.
        var property = await _propertyRepository.GetPropertyByIdAsync(propertyId, organizationId);
        if (property == null || property.OrganizationId != organizationId)
            return null;

        var cutoffDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-1));
        var reservations = await _reservationRepository.GetReservationActiveListByPropertyIdAsync(propertyId, organizationId);
        var calendarReservations = reservations.Where(r => r.DepartureDate > cutoffDate).ToList();

        return _calendarService.BuildPropertyCalendar(propertyId, calendarReservations, DateTimeOffset.UtcNow);
    }
}
