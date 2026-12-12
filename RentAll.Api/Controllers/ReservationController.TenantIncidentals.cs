
namespace RentAll.Api.Controllers
{
    public partial class ReservationController
    {
        #region Tenant Incidentals

        [HttpGet("tenant-incidentals/{reservationId:guid}")]
        public async Task<IActionResult> GetTenantIncidentals(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("ReservationId is required");

            try
            {
                var tenantIncidentals = await _reservationRepository.GetTenantIncidentalsByReservationIdAsync(reservationId, CurrentOrganizationId);
                if (tenantIncidentals == null)
                    return NoContent();

                var response = new TenantIncidentalsResponseDto(tenantIncidentals);
                var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
                if (reservation != null)
                {
                    var (payerContactId, payerError) = await _paymentGatewayManager.ResolveTenantIncidentalsPayerAsync(reservation, tenantIncidentals.TenantContactId);
                    if (payerError == null)
                    {
                        // The tenant's own card / bank account on file (not the reservation contact's).
                        response.HasCardOnFile = (await _paymentGatewayManager.GetChargeableCardsAsync(reservation, payerContactId)).Count > 0;
                        response.HasBankOnFile = (await _paymentGatewayManager.GetBankOnFileAsync(reservation, payerContactId)).BankId is > 0;
                    }
                }
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tenant incidentals for ReservationId: {ReservationId}", reservationId);
                return ServerError("An error occurred while retrieving the tenant incidentals");
            }
        }

        /// <summary>The reservations where the contact is the Tenant Incidentals tenant (their ReservationIds).</summary>
        [HttpGet("tenant-incidentals/by-contact/{contactId:guid}")]
        public async Task<IActionResult> GetTenantIncidentalsReservationIdsByContact(Guid contactId)
        {
            if (contactId == Guid.Empty)
                return BadRequest("ContactId is required");

            try
            {
                var records = await _reservationRepository.GetTenantIncidentalsByTenantContactIdAsync(contactId, CurrentOrganizationId);
                return Ok(records.Select(record => record.ReservationId).Distinct().ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tenant incidentals for ContactId: {ContactId}", contactId);
                return ServerError("An error occurred while retrieving the tenant's reservations");
            }
        }

        [HttpPut("tenant-incidentals/{reservationId:guid}")]
        public async Task<IActionResult> SaveTenantIncidentals(Guid reservationId, [FromBody] TenantIncidentalsDto dto)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("ReservationId is required");
            if (dto == null)
                return BadRequest("Tenant incidentals data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid tenant incidentals data");

            try
            {
                var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("Reservation not found");
                if (reservation.ReservationType != ReservationType.Corporate)
                    return BadRequest("Tenant incidentals are only available on Corporate reservations");

                var contact = await _contactRepository.GetContactByIdsAsync(dto.TenantContactId, CurrentOrganizationId);
                if (contact == null)
                    return BadRequest("Tenant contact not found");
                if (contact.EntityType != EntityType.Tenant)
                    return BadRequest("The tenant contact must be a Tenant");
                if (contact.OfficeId != reservation.OfficeId && !contact.OfficeAccess.Contains(reservation.OfficeId))
                    return BadRequest("The tenant contact must belong to the reservation's office");

                var saved = await _reservationRepository.SaveTenantIncidentalsAsync(dto.ToModel(reservationId, CurrentOrganizationId), CurrentUser);
                var response = new TenantIncidentalsResponseDto(saved);
                var (payerContactId, payerError) = await _paymentGatewayManager.ResolveTenantIncidentalsPayerAsync(reservation, saved.TenantContactId);
                if (payerError == null)
                {
                    // The tenant's own card / bank account on file (not the reservation contact's).
                    response.HasCardOnFile = (await _paymentGatewayManager.GetChargeableCardsAsync(reservation, payerContactId)).Count > 0;
                    response.HasBankOnFile = (await _paymentGatewayManager.GetBankOnFileAsync(reservation, payerContactId)).BankId is > 0;
                }
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving tenant incidentals for ReservationId: {ReservationId}", reservationId);
                return ServerError("An error occurred while saving the tenant incidentals");
            }
        }

        [HttpDelete("tenant-incidentals/{reservationId:guid}")]
        public async Task<IActionResult> DeleteTenantIncidentals(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("ReservationId is required");

            try
            {
                var existing = await _reservationRepository.GetTenantIncidentalsByReservationIdAsync(reservationId, CurrentOrganizationId);
                if (existing == null)
                    return NoContent();

                await _reservationRepository.DeleteTenantIncidentalsAsync(existing.TenantIncidentalsId, CurrentOrganizationId);
                // No tenant invoice any more: everything marked Tenant Pays goes back on the company's invoice.
                await _reservationRepository.ClearTenantPaysAsync(reservationId, CurrentOrganizationId, CurrentUser);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting tenant incidentals for ReservationId: {ReservationId}", reservationId);
                return ServerError("An error occurred while deleting the tenant incidentals");
            }
        }

        #endregion
    }
}
