namespace RentAll.Api.Dtos.Reservations.Reservations;

public static class GetReservationsDtoExtensions
{
    public static ReservationGetCriteria ToCriteria(this GetReservationsDto dto, Guid organizationId, string officeAccess)
    {
        return new ReservationGetCriteria
        {
            OrganizationId = organizationId,
            Offices = officeAccess,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate
        };
    }
}
