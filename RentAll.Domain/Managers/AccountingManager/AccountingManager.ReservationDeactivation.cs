using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

public partial class AccountingManager
{
    public const string UnpaidInvoicesBlockReservationDeactivationMessage =
        "A reservation with unpaid invoices cannot be made inactive.";

    public const string SecurityDepositBlocksReservationDeactivationMessage =
        "A reservation with a collected security deposit cannot be made inactive until the deposit is returned and the payment is processed.";

    public async Task ValidateReservationDeactivationAllowedAsync(Guid organizationId, Guid reservationId)
    {
        if (reservationId == Guid.Empty)
            throw new ArgumentException("ReservationId is required.", nameof(reservationId));

        var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, organizationId)
            ?? throw new InvalidOperationException("Reservation not found.");

        if (reservation.OfficeId <= 0)
            throw new InvalidOperationException("The reservation must have an office.");

        var collectedAmount = await GetSecurityDepositCollectedAmountAsync(organizationId, reservation.ReservationId, reservation.OfficeId);
        if (collectedAmount > 0m && (!reservation.DepositReturned || !reservation.PaymentProcessed))
            throw new InvalidOperationException(SecurityDepositBlocksReservationDeactivationMessage);

        var unpaidInvoices = (await _accountingRepository.GetInvoicesAsync(new InvoiceGetCriteria
        {
            OrganizationId = organizationId,
            OfficeIds = reservation.OfficeId.ToString(),
            ReservationId = reservationId,
            IncludeInactive = true,
            IncludePaid = false
        })).ToList();

        if (unpaidInvoices.Count > 0)
            throw new InvalidOperationException(UnpaidInvoicesBlockReservationDeactivationMessage);
    }
}
