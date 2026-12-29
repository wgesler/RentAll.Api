using RentAll.Api.Dtos.Reservations.Billed;
namespace RentAll.Api.Controllers;

public partial class ReservationController
{
    #region Billed Get

    [HttpPost("billed/search")]
    public async Task<IActionResult> SearchBilledMatchup([FromBody] GetBilledMatchupDto dto)
    {
        if (dto == null)
            return BadRequest("Billed search criteria is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var rows = await _accountingManager.GetBilledMatchupAsync(CurrentOrganizationId, dto.ResolvedOfficeIds);
            return Ok(rows.Select(row => new BilledResponseDto(row)).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching billed matchup rows");
            return ServerError("The billed rows could not be loaded.");
        }
    }

    [HttpGet("billed/reservation/{reservationId:guid}")]
    public async Task<IActionResult> GetBilledByReservationId(Guid reservationId)
    {
        if (reservationId == Guid.Empty)
            return BadRequest("Reservation is required.");

        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("The reservation could not be found. Please refresh the page and try again.");

            var billedRows = await _accountingManager.GetBilledByReservationIdAsync(CurrentOrganizationId, reservationId);
            if (billedRows.Count == 0)
                return NotFound("The billed rows could not be found. Please refresh the page and try again.");

            return Ok(billedRows.Select(row => new BilledResponseDto(row)).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting billed matchup by ReservationId: {ReservationId}", reservationId);
            return ServerError("The billed row could not be loaded.");
        }
    }

    #endregion

    #region Billed Post

    [HttpPost("billed")]
    public async Task<IActionResult> CreateBilled([FromBody] CreateBilledDto dto)
    {
        if (dto == null)
            return BadRequest("Billed information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(dto.ReservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("The reservation could not be found. Please refresh the page and try again.");

            var created = await _accountingManager.CreateBilledAsync(dto.ToModel(CurrentOrganizationId, CurrentUser), CurrentUser);
            return Ok(new BilledResponseDto(created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating billed matchup row");
            return ServerError("The billed row could not be saved.");
        }
    }

    [HttpPost("billed/rebuild")]
    public async Task<IActionResult> RebuildBilledMatchup([FromBody] GetBilledMatchupDto dto)
    {
        if (dto == null)
            return BadRequest("Billed rebuild criteria is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            await _accountingManager.RebuildReservationBilledMatchupAsync(CurrentOrganizationId, dto.ResolvedOfficeIds, CurrentUser);
            var rows = await _accountingManager.GetBilledMatchupAsync(CurrentOrganizationId, dto.ResolvedOfficeIds);
            return Ok(rows.Select(row => new BilledResponseDto(row)).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rebuilding billed matchup rows");
            return ServerError("The billed rows could not be rebuilt.");
        }
    }

    #endregion

    #region Billed Put

    [HttpPut("billed/reservation/{reservationId:guid}")]
    public async Task<IActionResult> UpdateBilledByReservationId(Guid reservationId, [FromBody] UpdateBilledDto dto)
    {
        if (reservationId == Guid.Empty)
            return BadRequest("Reservation is required.");
        if (dto == null)
            return BadRequest("Billed information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("The reservation could not be found. Please refresh the page and try again.");

            var existing = await _accountingManager.GetBilledByReservationIdAsync(CurrentOrganizationId, reservationId);
            if (existing.Count == 0)
                return NotFound("The billed rows could not be found. Please refresh the page and try again.");
            if (existing.All(row => row.MonthStart != dto.MonthStart))
                return NotFound("The billed row for this month could not be found. Please refresh the page and try again.");

            var updated = await _accountingManager.UpdateBilledByReservationIdAsync(
                dto.ToModel(CurrentOrganizationId, reservationId, CurrentUser),
                CurrentUser);
            if (updated == null)
                return NotFound("The billed row could not be found. Please refresh the page and try again.");

            return Ok(new BilledResponseDto(updated));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating billed matchup by ReservationId: {ReservationId}", reservationId);
            return ServerError("The billed row could not be saved.");
        }
    }

    [HttpPut("billed/{billedId:int}/ignore")]
    public async Task<IActionResult> SetBilledIgnoreById(int billedId, [FromBody] SetBilledIgnoreDto dto)
    {
        if (billedId <= 0)
            return BadRequest("Billed row is required.");
        if (dto == null)
            return BadRequest("Ignore information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var updated = await _accountingManager.SetBilledIgnoreByIdAsync(
                CurrentOrganizationId,
                billedId,
                dto.Ignore,
                CurrentUser);
            if (updated == null)
                return NotFound("The billed row could not be found. Please refresh the page and try again.");

            return Ok(new BilledResponseDto(updated));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting billed ignore for BilledId: {BilledId}", billedId);
            return ServerError("The ignore setting could not be saved.");
        }
    }

    #endregion

    #region Billed Delete

    [HttpDelete("billed/reservation/{reservationId:guid}")]
    public async Task<IActionResult> DeleteBilledByReservationId(Guid reservationId)
    {
        if (reservationId == Guid.Empty)
            return BadRequest("Reservation is required.");

        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("The reservation could not be found. Please refresh the page and try again.");

            var existing = await _accountingManager.GetBilledByReservationIdAsync(CurrentOrganizationId, reservationId);
            if (existing.Count == 0)
                return NotFound("The billed rows could not be found. Please refresh the page and try again.");

            await _accountingManager.DeleteBilledByReservationIdAsync(CurrentOrganizationId, reservationId);
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting billed matchup by ReservationId: {ReservationId}", reservationId);
            return ServerError("The billed row could not be deleted.");
        }
    }

    #endregion
}
