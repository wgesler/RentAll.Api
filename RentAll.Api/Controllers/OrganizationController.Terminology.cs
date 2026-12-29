namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {
        #region Get

        [HttpGet("terminology")]
        public async Task<IActionResult> GetAllTerminologies()
        {
            try
            {
                var terminologies = await _organizationRepository.GetTerminologiesByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
                return Ok(terminologies.Select(terminology => new TerminologyResponseDto(terminology)));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting terminology");
                return ServerError("The terminology could not be loaded.");
            }
        }

        [HttpGet("terminology/by-term")]
        public async Task<IActionResult> GetTerminologyByTerm([FromQuery] string term, [FromQuery] int officeId)
        {
            if (string.IsNullOrWhiteSpace(term))
                return BadRequest("Term is required.");

            if (officeId <= 0)
                return BadRequest("Office is required.");

            try
            {
                var terminology = await _organizationRepository.GetTerminologyByTermAsync(term.Trim(), CurrentOrganizationId, officeId);
                if (terminology == null)
                    return NotFound("The term could not be found. Please refresh the page and try again.");

                return Ok(new TerminologyResponseDto(terminology));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting terminology by term: {Term}", term);
                return ServerError("The term could not be loaded.");
            }
        }

        [HttpGet("terminology/{termId:int}")]
        public async Task<IActionResult> GetTerminologyById(int termId)
        {
            if (termId <= 0)
                return BadRequest("Term is required.");

            try
            {
                var terminology = await _organizationRepository.GetTerminologyByIdAsync(termId, CurrentOrganizationId);
                if (terminology == null)
                    return NotFound("The term could not be found. Please refresh the page and try again.");

                return Ok(new TerminologyResponseDto(terminology));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting terminology by ID: {TermId}", termId);
                return ServerError("The term could not be loaded.");
            }
        }

        #endregion

        #region Post

        [HttpPost("terminology")]
        public async Task<IActionResult> CreateTerminology([FromBody] TerminologyCreateDto dto)
        {
            if (dto == null)
                return BadRequest("Terminology information is required.");

            if (dto.OrganizationId != CurrentOrganizationId)
                return Unauthorized("You do not have access to this organization. Please contact your administrator.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var terminology = dto.ToModel();
                if (await _organizationRepository.GetTerminologyByTermAsync(terminology.Term, CurrentOrganizationId, terminology.OfficeId) != null)
                    return Conflict("This term already exists. Please enter a different one.");

                var created = await _organizationRepository.CreateTerminologyAsync(terminology);
                return Ok(new TerminologyResponseDto(created));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating terminology");
                return ServerError("The term could not be saved.");
            }
        }

        #endregion

        #region Put

        [HttpPut("terminology")]
        public async Task<IActionResult> UpdateTerminology([FromBody] TerminologyUpdateDto dto)
        {
            if (dto == null)
                return BadRequest("Terminology information is required.");

            if (dto.OrganizationId != CurrentOrganizationId)
                return Unauthorized("You do not have access to this organization. Please contact your administrator.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var existing = await _organizationRepository.GetTerminologyByIdAsync(dto.TermId, CurrentOrganizationId);
                if (existing == null)
                    return NotFound("The term could not be found. Please refresh the page and try again.");

                var terminology = dto.ToModel();
                var duplicate = await _organizationRepository.GetTerminologyByTermAsync(terminology.Term, CurrentOrganizationId, terminology.OfficeId);
                if (duplicate != null && duplicate.TermId != terminology.TermId)
                    return Conflict("This term already exists. Please enter a different one.");

                var updated = await _organizationRepository.UpdateTerminologyByIdAsync(terminology);
                return Ok(new TerminologyResponseDto(updated));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating terminology: {TermId}", dto.TermId);
                return ServerError("The term could not be saved.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("terminology/{termId:int}")]
        public async Task<IActionResult> DeleteTerminologyById(int termId)
        {
            if (termId <= 0)
                return BadRequest("Term is required.");

            try
            {
                var terminology = await _organizationRepository.GetTerminologyByIdAsync(termId, CurrentOrganizationId);
                if (terminology == null)
                    return NotFound("The term could not be found. Please refresh the page and try again.");

                await _organizationRepository.DeleteTerminologyByIdAsync(termId, CurrentOrganizationId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting terminology: {TermId}", termId);
                return ServerError("The term could not be deleted.");
            }
        }

        #endregion
    }
}
