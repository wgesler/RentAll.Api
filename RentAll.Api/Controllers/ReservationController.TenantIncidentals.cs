
namespace RentAll.Api.Controllers
{
    public partial class ReservationController
    {
        #region Tenant Incidentals

        [HttpGet("tenant-incidentals/{reservationId:guid}")]
        public async Task<IActionResult> GetTenantIncidentals(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("Reservation is required.");

            try
            {
                var tenantIncidentals = await _reservationRepository.GetTenantIncidentalsByReservationIdAsync(reservationId, CurrentOrganizationId);
                if (tenantIncidentals == null)
                    return NoContent();

                return Ok(new TenantIncidentalsResponseDto(tenantIncidentals));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tenant incidentals for ReservationId: {ReservationId}", reservationId);
                return ServerError("The tenant incidentals could not be loaded.");
            }
        }

        /// <summary>The reservations where the contact is the Tenant Incidentals tenant (their ReservationIds).</summary>
        [HttpGet("tenant-incidentals/by-contact/{contactId:guid}")]
        public async Task<IActionResult> GetTenantIncidentalsReservationIdsByContact(Guid contactId)
        {
            if (contactId == Guid.Empty)
                return BadRequest("Contact is required.");

            try
            {
                var records = await _reservationRepository.GetTenantIncidentalsByTenantContactIdAsync(contactId, CurrentOrganizationId);
                return Ok(records.Select(record => record.ReservationId).Distinct().ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tenant incidentals for ContactId: {ContactId}", contactId);
                return ServerError("The tenant's reservations could not be loaded.");
            }
        }

        [HttpPut("tenant-incidentals/{reservationId:guid}")]
        public async Task<IActionResult> SaveTenantIncidentals(Guid reservationId, [FromBody] TenantIncidentalsDto dto)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("Reservation is required.");
            if (dto == null)
                return BadRequest("Tenant incidentals information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid tenant incidentals data.");

            try
            {
                var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("The reservation could not be found. Please refresh the page and try again.");
                if (reservation.ReservationType != ReservationType.Corporate)
                    return BadRequest("Tenant incidentals are only available on Corporate reservations.");

                var contact = await _contactRepository.GetContactByIdsAsync(dto.TenantContactId, CurrentOrganizationId);
                if (contact == null)
                    return BadRequest("The tenant contact could not be found.");
                if (contact.EntityType != EntityType.Tenant)
                    return BadRequest("The tenant contact must be a Tenant.");
                if (contact.OfficeId != reservation.OfficeId && !contact.OfficeAccess.Contains(reservation.OfficeId))
                    return BadRequest("The tenant contact must belong to the reservation's office.");

                var saved = await _reservationRepository.SaveTenantIncidentalsAsync(dto.ToModel(reservationId, CurrentOrganizationId), CurrentUser);
                var response = new TenantIncidentalsResponseDto(saved);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving tenant incidentals for ReservationId: {ReservationId}", reservationId);
                return ServerError("The tenant incidentals could not be saved.");
            }
        }

        [HttpDelete("tenant-incidentals/{reservationId:guid}")]
        public async Task<IActionResult> DeleteTenantIncidentals(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("Reservation is required.");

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
                return ServerError("The tenant incidentals could not be removed.");
            }
        }

        #endregion
    }
}
