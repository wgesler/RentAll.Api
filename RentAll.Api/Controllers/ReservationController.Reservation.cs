
namespace RentAll.Api.Controllers
{
    public partial class ReservationController
    {

        #region Get

        [HttpGet("list")]
        public async Task<IActionResult> GetReservationListByOfficeIdAsync()
        {
            try
            {
                var list = await _reservationRepository.GetReservationListByOfficeIdAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var response = list.Select(r => new ReservationListResponseDto(r));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting reservations");
                return ServerError("An error occurred while retrieving reservations");
            }
        }

        [HttpGet("active-list")]
        public async Task<IActionResult> GetReservationActiveListByOfficeIdAsync()
        {
            try
            {
                var list = await _reservationRepository.GetReservationActiveListByOfficeIdAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var response = list.Select(r => new ReservationListResponseDto(r));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting reservations");
                return ServerError("An error occurred while retrieving reservations");
            }
        }

        [HttpGet("codes")]
        public async Task<IActionResult> GetReservationActiveCodesByOfficeIdsAsync()
        {
            try
            {
                var list = await _reservationRepository.GetReservationActiveCodesByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var response = list.Select(r => new ReservationCodeResponseDto(r));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting reservation codes");
                return ServerError("An error occurred while retrieving reservation codes");
            }
        }

        [HttpGet("property/{propertyId}")]
        public async Task<IActionResult> GetReservationListByPropertyIdAsync(Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property ID is required");

            try
            {
                var reservations = await _reservationRepository.GetReservationListByPropertyIdAsync(propertyId, CurrentOrganizationId);
                var response = reservations.Select(r => new ReservationListResponseDto(r));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting reservations by PropertyId: {PropertyId}", propertyId);
                return ServerError("An error occurred while retrieving reservations");
            }
        }

        [HttpGet("property/{propertyId}/active")]
        public async Task<IActionResult> GetReservationActiveListByPropertyIdAsync(Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property ID is required");

            try
            {
                var reservations = await _reservationRepository.GetReservationActiveListByPropertyIdAsync(propertyId, CurrentOrganizationId);
                var response = reservations.Select(r => new ReservationListResponseDto(r));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting reservations by PropertyId: {PropertyId}", propertyId);
                return ServerError("An error occurred while retrieving reservations");
            }
        }

        [HttpGet("owner/{ownerId}")]
        public async Task<IActionResult> GetReservationListByOwnerIdAsync(Guid ownerId)
        {
            if (ownerId == Guid.Empty)
                return Ok(Enumerable.Empty<ReservationListResponseDto>());

            try
            {
                var list = await _reservationRepository.GetReservationListByOwnerIdAsync(ownerId, CurrentOrganizationId, CurrentOfficeAccess);
                var response = list.Select(r => new ReservationListResponseDto(r));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting reservations by OwnerId: {OwnerId}", ownerId);
                return ServerError("An error occurred while retrieving reservations");
            }
        }

        [HttpGet("{reservationId}")]
        public async Task<IActionResult> GetReservationByIdAsync(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("Reservation ID is required");

            try
            {
                var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("Reservation not found");

                var response = new ReservationResponseDto(reservation);
                response.HasCardOnFile = (await _paymentGatewayManager.GetChargeableCardsAsync(reservation, null)).Count > 0;
                response.HasBankOnFile = (await _paymentGatewayManager.GetBankOnFileAsync(reservation, null)).BankId is > 0;
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting reservation by ID: {ReservationId}", reservationId);
                return ServerError("An error occurred while retrieving the reservation");
            }
        }
        #endregion

        #region Post
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateReservationDto dto)
        {
            if (dto == null)
                return BadRequest("Reservation data is required");

            var property = await _propertyRepository.GetPropertyByIdAsync(dto.PropertyId, dto.OrganizationId);
            if (property == null)
                return NotFound("Property not found");

            var (isValid, errorMessage) = dto.IsValid(property.PropertyLeaseType);
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                // Get a new Contact code
                var code = await _organizationManager.GenerateEntityCodeAsync(dto.OrganizationId, EntityType.Reservation);
                var reservation = dto.ToModel(code, CurrentUser);
                var createdReservation = await _reservationRepository.CreateAsync(reservation);

                var response = new ReservationResponseDto(createdReservation);
                response.HasCardOnFile = (await _paymentGatewayManager.GetChargeableCardsAsync(createdReservation, null)).Count > 0;
                response.HasBankOnFile = (await _paymentGatewayManager.GetBankOnFileAsync(createdReservation, null)).BankId is > 0;
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating reservation");
                return ServerError("An error occurred while creating the reservation");
            }
        }
        #endregion

        #region Put
        [HttpPut]
        public async Task<IActionResult> Update([FromBody] UpdateReservationDto dto)
        {
            if (dto == null)
                return BadRequest("Reservation data is required");

            var property = await _propertyRepository.GetPropertyByIdAsync(dto.PropertyId, CurrentOrganizationId);
            if (property == null)
                return NotFound("Property not found");

            var (isValid, errorMessage) = dto.IsValid(property.PropertyLeaseType);
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                var existingReservation = await _reservationRepository.GetReservationByIdAsync(dto.ReservationId, CurrentOrganizationId);
                if (existingReservation == null)
                    return NotFound("Reservation not found");

                var reservation = dto.ToModel(CurrentUser, existingReservation);
                if (existingReservation.IsActive && !reservation.IsActive)
                    await _accountingManager.ValidateReservationDeactivationAllowedAsync(CurrentOrganizationId, dto.ReservationId);
                reservation.CurrentInvoiceNo = existingReservation.CurrentInvoiceNo;
                var updatedReservation = await _reservationRepository.UpdateByIdAsync(reservation);
                var response = new ReservationResponseDto(updatedReservation);
                response.HasCardOnFile = (await _paymentGatewayManager.GetChargeableCardsAsync(updatedReservation, null)).Count > 0;
                response.HasBankOnFile = (await _paymentGatewayManager.GetBankOnFileAsync(updatedReservation, null)).BankId is > 0;
                return Ok(response);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating reservation: {ReservationId}", dto.ReservationId);
                return ServerError("An error occurred while updating the reservation");
            }
        }

        [HttpPut("{reservationId}/deactivate")]
        public async Task<IActionResult> DeactivateReservationById(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("Reservation ID is required");

            try
            {
                await _accountingManager.ValidateReservationDeactivationAllowedAsync(CurrentOrganizationId, reservationId);

                var result = await _reservationRepository.SetReservationActiveStateAsync(
                    CurrentOrganizationId, reservationId, isActive: false, CurrentUser);
                if (!result.ReservationUpdated)
                    return NotFound("Reservation not found");

                return Ok(new ReservationActiveStateResponseDto(result));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating reservation: {ReservationId}", reservationId);
                return ServerError("An error occurred while deactivating the reservation");
            }
        }

        [HttpPut("{reservationId}/activate")]
        public async Task<IActionResult> ActivateReservationById(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("Reservation ID is required");

            try
            {
                var result = await _reservationRepository.SetReservationActiveStateAsync(
                    CurrentOrganizationId, reservationId, isActive: true, CurrentUser);
                if (!result.ReservationUpdated)
                    return NotFound("Reservation not found");

                return Ok(new ReservationActiveStateResponseDto(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error activating reservation: {ReservationId}", reservationId);
                return ServerError("An error occurred while activating the reservation");
            }
        }

        #endregion

        #region Delete
        [HttpDelete("{reservationId}")]
        public async Task<IActionResult> DeleteReservationByIdAsync(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("Reservation ID is required");

            try
            {
                await _accountingManager.DeleteInvoicesByReservationIdAsync(CurrentOrganizationId, reservationId, CurrentUser);
                await _reservationRepository.DeleteReservationByIdAsync(reservationId, CurrentOrganizationId);
                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting reservation: {ReservationId}", reservationId);
                return ServerError("An error occurred while deleting the reservation");
            }
        }

        #endregion
    }
}
