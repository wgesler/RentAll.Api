namespace RentAll.Api.Controllers;

public partial class ReservationController
{
    #region Get

    [HttpGet("rent-history/reservation/{reservationId}")]
    public async Task<IActionResult> GetRentHistoryByReservationId(Guid reservationId)
    {
        if (reservationId == Guid.Empty)
            return BadRequest("ReservationId is required");

        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("Reservation not found");

            var rentHistories = await _reservationRepository.GetRentHistoryByReservationIdAsync(CurrentOrganizationId, reservationId);
            return Ok(rentHistories.Select(p => new RentHistoryResponseDto(p)));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting rent history by ReservationId: {ReservationId}", reservationId);
            return ServerError("An error occurred while retrieving rent history");
        }
    }

    #endregion

    #region Post

    [HttpPost("rent-history")]
    public async Task<IActionResult> CreateRentHistory([FromBody] CreateRentHistoryDto dto)
    {
        if (dto == null)
            return BadRequest("Rent history data is required");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(dto.ReservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("Reservation not found");

            var rentHistoryValidation = await _reservationManager.ValidateRentHistoryAsync(reservation, dto.StartDate, dto.EndDate);
            if (!rentHistoryValidation.IsValid)
                return BadRequest(rentHistoryValidation.ErrorMessage ?? "Invalid request data");

            var created = await _reservationRepository.CreateRentHistoryAsync(dto.ToModel(CurrentOrganizationId, CurrentUser));
            return Ok(new RentHistoryResponseDto(created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating rent history");
            return ServerError("An error occurred while creating the rent history");
        }
    }

    [HttpPost("rent-history/apply-rent-change")]
    public async Task<IActionResult> ApplyReservationRentChange([FromBody] ApplyReservationRentChangeDto dto)
    {
        if (dto == null)
            return BadRequest("Rent change data is required");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(dto.ReservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("Reservation not found");

            var rentHistories = await _reservationManager.ApplyReservationRentChangeAsync(reservation, dto.NewAmount, dto.EffectiveDate, CurrentUser);
            return Ok(rentHistories.Select(p => new RentHistoryResponseDto(p)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error applying reservation rent change: {ReservationId}", dto.ReservationId);
            return ServerError("An error occurred while applying the rent change");
        }
    }

    #endregion

    #region Put

    [HttpPut("rent-history")]
    public async Task<IActionResult> UpdateRentHistory([FromBody] UpdateRentHistoryDto dto)
    {
        if (dto == null)
            return BadRequest("Rent history data is required");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(dto.ReservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("Reservation not found");

            var existingRentHistory = await _reservationRepository.GetRentHistoryByIdAsync(dto.RentHistoryId, CurrentOrganizationId);
            if (existingRentHistory == null)
                return NotFound("Rent history not found");

            var rentHistoryValidation = await _reservationManager.ValidateRentHistoryAsync(reservation, dto.StartDate, dto.EndDate, dto.RentHistoryId);
            if (!rentHistoryValidation.IsValid)
                return BadRequest(rentHistoryValidation.ErrorMessage ?? "Invalid request data");

            var updated = await _reservationRepository.UpdateRentHistoryByIdAsync(dto.ToModel(CurrentOrganizationId, CurrentUser));
            return Ok(new RentHistoryResponseDto(updated));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating rent history: {RentHistoryId}", dto.RentHistoryId);
            return ServerError("An error occurred while updating the rent history");
        }
    }

    #endregion

    #region Delete

    [HttpDelete("rent-history/{rentHistoryId}")]
    public async Task<IActionResult> DeleteRentHistoryById(int rentHistoryId)
    {
        if (rentHistoryId <= 0)
            return BadRequest("RentHistoryId is required");

        try
        {
            var existingRentHistory = await _reservationRepository.GetRentHistoryByIdAsync(rentHistoryId, CurrentOrganizationId);
            if (existingRentHistory == null)
                return NotFound("Rent history not found");

            await _reservationRepository.DeleteRentHistoryByIdAsync(rentHistoryId, CurrentOrganizationId);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting rent history: {RentHistoryId}", rentHistoryId);
            return ServerError("An error occurred while deleting the rent history");
        }
    }

    #endregion
}
