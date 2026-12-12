using RentAll.Domain.Models;

namespace RentAll.Domain.Helpers;

public static class ReservationBillingDates
{
    public static DateOnly ResolveBillingArrivalDate(Reservation reservation)
        => reservation.BillingStartDate ?? reservation.ArrivalDate;

    public static DateOnly ResolveBillingDepartureDate(Reservation reservation)
        => reservation.BillingEndDate ?? reservation.DepartureDate;
}
