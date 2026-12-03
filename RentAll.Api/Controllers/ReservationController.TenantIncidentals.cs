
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

                return Ok(new TenantIncidentalsResponseDto(tenantIncidentals));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tenant incidentals for ReservationId: {ReservationId}", reservationId);
                return ServerError("An error occurred while retrieving the tenant incidentals");
            }
        }

        [HttpPut("tenant-incidentals/{reservationId:guid}")]
        public async Task<IActionResult> SaveTenantIncidentals(Guid reservationId, [FromBody] TenantIncidentalsDto dto)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("ReservationId is required");
            if (dto == null)
                return BadRequest("Tenant incidentals data is required");
            if (dto.TenantContactId == Guid.Empty)
                return BadRequest("A tenant contact is required");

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

                var saved = await _reservationRepository.SaveTenantIncidentalsAsync(dto.ToModel(reservationId, CurrentOrganizationId), CurrentUser);
                return Ok(new TenantIncidentalsResponseDto(saved));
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
