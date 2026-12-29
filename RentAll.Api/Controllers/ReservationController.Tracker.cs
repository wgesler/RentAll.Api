namespace RentAll.Api.Controllers
{
    public partial class ReservationController
    {
        #region Get
        [HttpGet("tracker-response/reservation/{reservationId}")]
        public async Task<IActionResult> GetTrackerResponsesByReservationId(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("Reservation is required.");

            try
            {
                var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("The reservation could not be found. Please refresh the page and try again.");

                var responses = await _reservationRepository.GetTrackerResponsesByReservationIdAsync(reservationId);
                var response = responses.Select(r => new ReservationTrackerResponseResponseDto(r));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tracker responses by ReservationId: {ReservationId}", reservationId);
                return ServerError("The trackers could not be loaded.");
            }
        }

        [HttpGet("tracker-response-option/reservation/{reservationId}")]
        public async Task<IActionResult> GetTrackerResponseOptionsByReservationId(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("Reservation is required.");

            try
            {
                var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("The reservation could not be found. Please refresh the page and try again.");

                var options = await _reservationRepository.GetTrackerResponseOptionsByReservationIdAsync(reservationId);
                var response = options.Select(o => new ReservationTrackerResponseOptionResponseDto(o));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tracker response options by ReservationId: {ReservationId}", reservationId);
                return ServerError("The trackers could not be loaded.");
            }
        }

        [HttpPost("tracker-response/reservations")]
        public async Task<IActionResult> GetTrackerResponsesByReservationIds([FromBody] ReservationTrackerResponseGetByIdsDto dto)
        {
            if (dto == null)
                return BadRequest("Please select at least one reservation.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var reservationIds = (dto.ReservationIds ?? new List<Guid>()).Distinct().ToList();
                if (reservationIds.Count == 0)
                    return Ok(new ReservationTrackerResponseGetByIdsResponseDto());

                var joinedIds = string.Join(",", reservationIds);
                var responses = await _reservationRepository.GetTrackerResponsesByReservationIdsAsync(CurrentOrganizationId, joinedIds);
                var options = await _reservationRepository.GetTrackerResponseOptionsByReservationIdsAsync(CurrentOrganizationId, joinedIds);
                return Ok(new ReservationTrackerResponseGetByIdsResponseDto
                {
                    Responses = responses.Select(r => new ReservationTrackerResponseResponseDto(r)).ToList(),
                    Options = options.Select(o => new ReservationTrackerResponseOptionResponseDto(o)).ToList()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tracker responses by reservation ids");
                return ServerError("The trackers could not be loaded.");
            }
        }
        #endregion

        #region Post
        [HttpPost("tracker-response")]
        public async Task<IActionResult> CreateTrackerResponse([FromBody] ReservationTrackerResponseCreateDto dto)
        {
            if (dto == null)
                return BadRequest("Tracker response information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var reservation = await _reservationRepository.GetReservationByIdAsync(dto.ReservationId, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("The reservation could not be found. Please refresh the page and try again.");

                var trackerResponse = new TrackerResponse
                {
                    TrackerDefinitionId = dto.TrackerDefinitionId,
                    PropertyId = reservation.PropertyId,
                    ReservationId = dto.ReservationId,
                    EntityTypeId = (int)EntityType.Reservation,
                    EntityId = dto.ReservationId,
                    IsChecked = dto.IsChecked,
                    CheckedOn = dto.CheckedOn,
                    CheckedBy = dto.CheckedBy,
                    CreatedBy = CurrentUser
                };

                var created = await _reservationRepository.CreateTrackerResponseAsync(trackerResponse);
                return Ok(new ReservationTrackerResponseResponseDto(created));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating tracker response for ReservationId: {ReservationId}", dto.ReservationId);
                return ServerError("The tracker could not be updated.");
            }
        }

        [HttpPost("tracker-response-option")]
        public async Task<IActionResult> CreateTrackerResponseOption([FromBody] ReservationTrackerResponseOptionCreateDto dto)
        {
            if (dto == null)
                return BadRequest("Tracker response option information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var existingResponse = await _reservationRepository.GetTrackerResponseByIdAsync(dto.TrackerResponseId);
                if (existingResponse == null)
                    return NotFound("The tracker response could not be found. Please refresh the page and try again.");

                if (!existingResponse.ReservationId.HasValue)
                    return BadRequest("This tracker response does not belong to a reservation.");

                var reservation = await _reservationRepository.GetReservationByIdAsync(existingResponse.ReservationId.Value, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("The reservation could not be found. Please refresh the page and try again.");

                var trackerResponseOption = dto.ToModel(CurrentUser);
                var created = await _reservationRepository.CreateTrackerResponseOptionAsync(trackerResponseOption);
                return Ok(new ReservationTrackerResponseOptionResponseDto(created));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating tracker response option for TrackerResponseId: {TrackerResponseId}", dto.TrackerResponseId);
                return ServerError("The tracker could not be updated.");
            }
        }
        #endregion

        #region Put
        [HttpPut("tracker-response")]
        public async Task<IActionResult> UpdateTrackerResponse([FromBody] ReservationTrackerResponseUpdateDto dto)
        {
            if (dto == null)
                return BadRequest("Tracker response information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var reservation = await _reservationRepository.GetReservationByIdAsync(dto.ReservationId, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("The reservation could not be found. Please refresh the page and try again.");

                var existing = await _reservationRepository.GetTrackerResponseByIdAsync(dto.TrackerResponseId);
                if (existing == null)
                    return NotFound("The tracker response could not be found. Please refresh the page and try again.");

                var trackerResponse = new TrackerResponse
                {
                    TrackerResponseId = dto.TrackerResponseId,
                    TrackerDefinitionId = dto.TrackerDefinitionId,
                    PropertyId = reservation.PropertyId,
                    ReservationId = dto.ReservationId,
                    EntityTypeId = (int)EntityType.Reservation,
                    EntityId = dto.ReservationId,
                    IsChecked = dto.IsChecked,
                    CheckedOn = dto.CheckedOn,
                    CheckedBy = dto.CheckedBy,
                    ModifiedBy = CurrentUser
                };

                var updated = await _reservationRepository.UpdateTrackerResponseByIdAsync(trackerResponse);
                return Ok(new ReservationTrackerResponseResponseDto(updated));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating tracker response: {TrackerResponseId}", dto.TrackerResponseId);
                return ServerError("The tracker could not be updated.");
            }
        }

        [HttpPut("tracker-response-option")]
        public async Task<IActionResult> UpdateTrackerResponseOption([FromBody] ReservationTrackerResponseOptionUpdateDto dto)
        {
            if (dto == null)
                return BadRequest("Tracker response option information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var existingResponse = await _reservationRepository.GetTrackerResponseByIdAsync(dto.TrackerResponseId);
                if (existingResponse == null)
                    return NotFound("The tracker response could not be found. Please refresh the page and try again.");

                if (!existingResponse.ReservationId.HasValue)
                    return BadRequest("This tracker response does not belong to a reservation.");

                var reservation = await _reservationRepository.GetReservationByIdAsync(existingResponse.ReservationId.Value, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("The reservation could not be found. Please refresh the page and try again.");

                var updated = await _reservationRepository.UpdateTrackerResponseOptionByIdAsync(dto.TrackerResponseId, dto.TrackerDefinitionOptionId, dto.NewTrackerDefinitionOptionId);
                return Ok(new ReservationTrackerResponseOptionResponseDto(updated));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating tracker response option for TrackerResponseId: {TrackerResponseId}", dto.TrackerResponseId);
                return ServerError("The tracker could not be updated.");
            }
        }
        #endregion

        #region Delete
        [HttpDelete("tracker-response/{trackerResponseId:guid}")]
        public async Task<IActionResult> DeleteTrackerResponseById(Guid trackerResponseId)
        {
            if (trackerResponseId == Guid.Empty)
                return BadRequest("Tracker response is required.");

            try
            {
                var existing = await _reservationRepository.GetTrackerResponseByIdAsync(trackerResponseId);
                if (existing == null)
                    return NotFound("The tracker response could not be found. Please refresh the page and try again.");

                if (!existing.ReservationId.HasValue)
                    return BadRequest("This tracker response does not belong to a reservation.");

                var reservation = await _reservationRepository.GetReservationByIdAsync(existing.ReservationId.Value, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("The reservation could not be found. Please refresh the page and try again.");

                await _reservationRepository.DeleteTrackerResponseByIdAsync(trackerResponseId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting tracker response: {TrackerResponseId}", trackerResponseId);
                return ServerError("The tracker could not be updated.");
            }
        }

        [HttpDelete("tracker-response-option/{trackerResponseId:guid}/{trackerDefinitionOptionId:guid}")]
        public async Task<IActionResult> DeleteTrackerResponseOptionById(Guid trackerResponseId, Guid trackerDefinitionOptionId)
        {
            if (trackerResponseId == Guid.Empty)
                return BadRequest("Tracker response is required.");

            if (trackerDefinitionOptionId == Guid.Empty)
                return BadRequest("Tracker definition option is required.");

            try
            {
                var existingResponse = await _reservationRepository.GetTrackerResponseByIdAsync(trackerResponseId);
                if (existingResponse == null)
                    return NotFound("The tracker response could not be found. Please refresh the page and try again.");

                if (!existingResponse.ReservationId.HasValue)
                    return BadRequest("This tracker response does not belong to a reservation.");

                var reservation = await _reservationRepository.GetReservationByIdAsync(existingResponse.ReservationId.Value, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("The reservation could not be found. Please refresh the page and try again.");

                await _reservationRepository.DeleteTrackerResponseOptionByIdAsync(trackerResponseId, trackerDefinitionOptionId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting tracker response option for TrackerResponseId: {TrackerResponseId}", trackerResponseId);
                return ServerError("The tracker could not be updated.");
            }
        }
        #endregion
    }
}
