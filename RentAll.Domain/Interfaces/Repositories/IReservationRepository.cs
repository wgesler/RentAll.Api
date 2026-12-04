using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Repositories;

public interface IReservationRepository
{
    #region Reservation
    Task<IEnumerable<ReservationList>> GetReservationListByOfficeIdAsync(Guid organizationId, string officeAccess);
    Task<IEnumerable<ReservationDeparture>> GetMonthlyDepartedReservationsAsync(Guid organizationId, string officeAccess, DateOnly? startDate = null, DateOnly? endDate = null);
    Task<IEnumerable<ReservationList>> GetReservationListByOwnerIdAsync(Guid ownerId, Guid organizationId, string officeAccess);
    Task<IEnumerable<ReservationList>> GetReservationActiveListByOfficeIdAsync(Guid organizationId, string officeAccess);
    Task<IEnumerable<Reservation>> GetActiveReservationsByOfficeIdsAsync(Guid organizationId, string officeAccess);
    Task<IEnumerable<ReservationCodes>> GetReservationActiveCodesByOfficeIdsAsync(Guid organizationId, string officeAccess);
    Task<IEnumerable<ReservationList>> GetReservationListByPropertyIdAsync(Guid propertyId, Guid organizationId);
    Task<IEnumerable<ReservationList>> GetReservationActiveListByPropertyIdAsync(Guid propertyId, Guid organizationId);
    Task<bool> WasRentedThisMonthAsync(Guid propertyId, Guid organizationId, DateOnly? asOfDate = null);
    Task<bool> WasRentedPreviousMonthAsync(Guid propertyId, Guid organizationId, DateOnly? asOfDate = null);
    Task<Reservation?> GetReservationByIdAsync(Guid reservationId, Guid organizationId);
    Task<Reservation?> GetReservationByIdAsync(Guid reservationId);
    Task<Reservation?> GetReservationByPropertyCodeAndExternalRefNoAsync(Guid organizationId, string propertyCode, string externalRefNo);
    Task<IEnumerable<Reservation>> GetExternalReservationsByOfficeAsync(Guid organizationId, int officeId);

    Task<Reservation> CreateAsync(Reservation reservation);
    Task<Reservation> UpdateByIdAsync(Reservation reservation);
    Task MarkDepositReturnedAsync(Guid reservationId, Guid organizationId, Guid modifiedBy);
    Task<string?> GetLeaseAgreementPathAsync(Guid reservationId, Guid organizationId);
    Task<TenantIncidentals?> GetTenantIncidentalsByReservationIdAsync(Guid reservationId, Guid organizationId);
    Task<IReadOnlyList<TenantIncidentals>> GetTenantIncidentalsByTenantContactIdAsync(Guid tenantContactId, Guid organizationId);
    Task<(Guid ReservationId, bool IsTenant)?> GetCurrentReservationForContactAsync(Guid contactId, Guid organizationId);
    Task<TenantIncidentals> SaveTenantIncidentalsAsync(TenantIncidentals model, Guid currentUser);
    Task DeleteTenantIncidentalsAsync(Guid tenantIncidentalsId, Guid organizationId);
    Task ClearTenantPaysAsync(Guid reservationId, Guid organizationId, Guid modifiedBy);
    Task UpdateLeaseAgreementPathAsync(Guid reservationId, Guid organizationId, string? leaseAgreementPath, Guid modifiedBy);
    Task ClearDepositReturnedAsync(Guid reservationId, Guid organizationId, Guid modifiedBy);
    Task MarkPaymentProcessedAsync(Guid reservationId, Guid organizationId, Guid modifiedBy);
    Task ClearPaymentProcessedAsync(Guid reservationId, Guid organizationId, Guid modifiedBy);
    Task DeleteReservationByIdAsync(Guid reservationId, Guid organizationId);
    Task<ReservationActiveStateResult> SetReservationActiveStateAsync(Guid organizationId, Guid reservationId, bool isActive, Guid modifiedBy);
    #endregion

    #region Lease Information
    Task<LeaseInformation?> GetLeaseInformationByIdAsync(Guid leaseInformationId, Guid organizationId);
    Task<LeaseInformation?> GetLeaseInformationByPropertyIdAsync(Guid propertyId, Guid organizationId, int? officeId = null);
    Task<LeaseInformation?> GetLeaseInformationByScopeAsync(Guid organizationId, int? officeId, Guid? propertyId);
    Task<LeaseInformation?> GetLeaseInformationByExactScopeAsync(Guid organizationId, int? officeId, Guid? propertyId);

    Task<LeaseInformation> CreateLeaseInformationAsync(LeaseInformation leaseInformation);
    Task<LeaseInformation> UpdateLeaseInformationByIdAsync(LeaseInformation leaseInformation);
    Task DeleteLeaseInformationByIdAsync(Guid leaseInformationId, Guid organizationId, Guid modifiedBy);
    #endregion

    #region Tracker Responses
    Task<IEnumerable<TrackerResponse>> GetTrackerResponsesByReservationIdAsync(Guid reservationId);
    Task<IEnumerable<TrackerResponse>> GetTrackerResponsesByReservationIdsAsync(Guid organizationId, string reservationIds);
    Task<IEnumerable<TrackerResponseOption>> GetTrackerResponseOptionsByReservationIdAsync(Guid reservationId);
    Task<IEnumerable<TrackerResponseOption>> GetTrackerResponseOptionsByReservationIdsAsync(Guid organizationId, string reservationIds);
    Task<TrackerResponse?> GetTrackerResponseByIdAsync(Guid trackerResponseId);
    Task<TrackerResponse> CreateTrackerResponseAsync(TrackerResponse trackerResponse);
    Task<TrackerResponse> UpdateTrackerResponseByIdAsync(TrackerResponse trackerResponse);
    Task DeleteTrackerResponseByIdAsync(Guid trackerResponseId);

    Task<TrackerResponseOption?> GetTrackerResponseOptionByIdAsync(Guid trackerResponseId, Guid trackerDefinitionOptionId);
    Task<TrackerResponseOption> CreateTrackerResponseOptionAsync(TrackerResponseOption trackerResponseOption);
    Task<TrackerResponseOption> UpdateTrackerResponseOptionByIdAsync(Guid trackerResponseId, Guid trackerDefinitionOptionId, Guid newTrackerDefinitionOptionId);
    Task DeleteTrackerResponseOptionByIdAsync(Guid trackerResponseId, Guid trackerDefinitionOptionId);
    #endregion

    #region Reservation Payments
    Task<IEnumerable<ReservationPayment>> GetReservationPaymentsByReservationIdAsync(Guid organizationId, Guid reservationId);
    Task<ReservationPayment?> GetReservationPaymentByIdAsync(int reservationPaymentId, Guid organizationId);
    Task<ReservationPayment> CreateReservationPaymentAsync(ReservationPayment payment);
    Task<ReservationPayment> UpdateReservationPaymentByIdAsync(ReservationPayment payment);
    Task DeleteReservationPaymentByIdAsync(int reservationPaymentId, Guid organizationId);
    Task<IEnumerable<ReservationPayment>> ApplyReservationRentChangeAsync(Reservation reservation, decimal newAmount, DateOnly effectiveDate, Guid modifiedBy);
    #endregion
}
