using RentAll.Api.Dtos.Accounting.ClosedDate;

namespace RentAll.Api.Controllers
{
    public partial class AccountingController
    {
        #region Get

        [HttpPost("closed-date/search")]
        public async Task<IActionResult> SearchClosedDate([FromBody] GetClosedDateByCriteriaDto dto)
        {
            if (dto == null)
                return BadRequest("Closed date search criteria is required.");

            var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid closed date search criteria.");

            try
            {
                var closedDates = await _accountingRepository.GetClosedDateByCriteriaAsync(
                    CurrentOrganizationId,
                    dto.ToOfficeIdsCsv(),
                    dto.StartDate,
                    dto.EndDate,
                    dto.PostingStatusId);
                var response = closedDates.Select(item => new ClosedDateResponseDto(item)).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching closed date");
                return ServerError("The closed date could not be loaded.");
            }
        }

        [HttpGet("closed-date/office/{officeId:int}/closedDateId/{closedDateId:int}")]
        public async Task<IActionResult> GetClosedDateById(int officeId, int closedDateId)
        {
            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == officeId))
                return Unauthorized("You do not have access to this office's closed date. Please contact your administrator.");

            if (closedDateId <= 0)
                return BadRequest("Please select a valid closed date.");

            try
            {
                var closedDate = await _accountingRepository.GetClosedDateByIdAsync(closedDateId, CurrentOrganizationId, officeId);
                if (closedDate == null)
                    return NotFound("The closed date could not be found. Please refresh the page and try again.");

                return Ok(new ClosedDateResponseDto(closedDate));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting closed date by ID: {ClosedDateId}", closedDateId);
                return ServerError("The closed date could not be loaded.");
            }
        }

        #endregion

        #region Post

        [HttpPost("closed-date")]
        public async Task<IActionResult> CreateClosedDate([FromBody] CreateClosedDateDto dto)
        {
            if (dto == null)
                return BadRequest("Closed date information is required.");

            var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid closed date request.");

            try
            {
                var closedDate = dto.ToModel(CurrentOrganizationId);
                var createdClosedDate = await _accountingRepository.CreateClosedDateAsync(closedDate);
                return Ok(new ClosedDateResponseDto(createdClosedDate));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating closed date");
                return ServerError("The closed date could not be saved.");
            }
        }

        #endregion

        #region Put

        [HttpPut("closed-date")]
        public async Task<IActionResult> UpdateClosedDate([FromBody] UpdateClosedDateDto dto)
        {
            if (dto == null)
                return BadRequest("Closed date information is required.");

            var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid closed date request.");

            try
            {
                var existingClosedDate = await _accountingRepository.GetClosedDateByIdAsync(dto.ClosedDateId, CurrentOrganizationId, dto.OfficeId);
                if (existingClosedDate == null)
                    return NotFound("The closed date could not be found. Please refresh the page and try again.");

                var closedDate = dto.ToModel(CurrentOrganizationId);
                var updatedClosedDate = await _accountingRepository.UpdateClosedDateByIdAsync(closedDate);
                return Ok(new ClosedDateResponseDto(updatedClosedDate));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating closed date: {ClosedDateId}", dto.ClosedDateId);
                return ServerError("The closed date could not be saved.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("closed-date/office/{officeId:int}/closedDateId/{closedDateId:int}")]
        public async Task<IActionResult> DeleteClosedDateById(int officeId, int closedDateId)
        {
            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == officeId))
                return Unauthorized("You do not have access to this office's closed date. Please contact your administrator.");

            if (closedDateId <= 0)
                return BadRequest("Please select a valid closed date.");

            try
            {
                await _accountingRepository.DeleteClosedDateByIdAsync(closedDateId, CurrentOrganizationId, officeId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting closed date: {ClosedDateId}", closedDateId);
                return ServerError("The closed date could not be deleted.");
            }
        }

        #endregion
    }
}
