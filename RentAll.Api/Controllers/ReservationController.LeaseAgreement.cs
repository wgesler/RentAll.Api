
namespace RentAll.Api.Controllers
{
    public partial class ReservationController
    {
        #region Lease Agreement

        [HttpGet("lease-agreement/{reservationId:guid}")]
        public async Task<IActionResult> GetLeaseAgreement(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("ReservationId is required");

            try
            {
                var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("Reservation not found");

                var officeName = (await _organizationRepository.GetOfficeByIdAsync(reservation.OfficeId, CurrentOrganizationId))?.Name;
                var path = await _reservationRepository.GetLeaseAgreementPathAsync(reservationId, CurrentOrganizationId);

                return Ok(new LeaseAgreementResponseDto
                {
                    ReservationId = reservationId,
                    LeaseAgreementPath = path,
                    LeaseAgreementFileDetails = await _fileAttachmentHelper.GetDocumentDetailsForResponseAsync(CurrentOrganizationId, officeName, path)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting lease agreement for ReservationId: {ReservationId}", reservationId);
                return ServerError("An error occurred while retrieving the lease agreement");
            }
        }

        [HttpPut("lease-agreement/{reservationId:guid}")]
        public async Task<IActionResult> UpdateLeaseAgreement(Guid reservationId, [FromBody] UpdateLeaseAgreementDto dto)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("ReservationId is required");
            if (dto == null)
                return BadRequest("Lease agreement data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid lease agreement data");

            try
            {
                var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("Reservation not found");

                var officeName = (await _organizationRepository.GetOfficeByIdAsync(reservation.OfficeId, CurrentOrganizationId))?.Name;
                var existingPath = await _reservationRepository.GetLeaseAgreementPathAsync(reservationId, CurrentOrganizationId);

                var path = await _fileAttachmentHelper.ResolveDocumentPathForUpdateAsync(CurrentOrganizationId, officeName, dto.LeaseAgreementFileDetails, DocumentType.SignedLeases, existingPath, dto.LeaseAgreementPath);
                await _reservationRepository.UpdateLeaseAgreementPathAsync(reservationId, CurrentOrganizationId, path, CurrentUser);

                return Ok(new LeaseAgreementResponseDto
                {
                    ReservationId = reservationId,
                    LeaseAgreementPath = path,
                    LeaseAgreementFileDetails = await _fileAttachmentHelper.GetDocumentDetailsForResponseAsync(CurrentOrganizationId, officeName, path)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating lease agreement for ReservationId: {ReservationId}", reservationId);
                return ServerError("An error occurred while saving the lease agreement");
            }
        }

        [HttpDelete("lease-agreement/{reservationId:guid}")]
        public async Task<IActionResult> DeleteLeaseAgreement(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("ReservationId is required");

            try
            {
                var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("Reservation not found");

                var officeName = (await _organizationRepository.GetOfficeByIdAsync(reservation.OfficeId, CurrentOrganizationId))?.Name;
                var existingPath = await _reservationRepository.GetLeaseAgreementPathAsync(reservationId, CurrentOrganizationId);

                if (!string.IsNullOrWhiteSpace(existingPath))
                    await _fileService.DeleteDocumentAsync(CurrentOrganizationId, officeName, existingPath);
                await _reservationRepository.UpdateLeaseAgreementPathAsync(reservationId, CurrentOrganizationId, null, CurrentUser);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting lease agreement for ReservationId: {ReservationId}", reservationId);
                return ServerError("An error occurred while deleting the lease agreement");
            }
        }

        #endregion
    }
}
