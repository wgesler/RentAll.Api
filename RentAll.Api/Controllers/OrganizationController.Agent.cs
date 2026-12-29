
namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {

        #region Get

        [HttpGet("agent")]
        public async Task<IActionResult> GetAllAgents()
        {
            try
            {
                var agents = await _organizationRepository.GetAgentsByOrganizationIdAsync(CurrentOrganizationId);
                var response = agents.Select(a => new AgentResponseDto(a));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all agents");
                return ServerError("The agents could not be loaded.");
            }
        }

        [HttpGet("agent/{agentId}")]
        public async Task<IActionResult> GetAgentById(Guid agentId)
        {
            if (agentId == Guid.Empty)
                return BadRequest("Agent is required.");

            try
            {
                var agent = await _organizationRepository.GetAgentByIdAsync(agentId, CurrentOrganizationId);
                if (agent == null)
                    return NotFound("The agent could not be found. Please refresh the page and try again.");

                return Ok(new AgentResponseDto(agent));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting agent by ID: {AgentId}", agentId);
                return ServerError("The agent could not be loaded.");
            }
        }

        [HttpGet("agent/exists/{agentCode}")]
        public async Task<IActionResult> ExistsByCode(string agentCode)
        {
            if (string.IsNullOrWhiteSpace(agentCode))
                return BadRequest("Agent Code is required.");

            try
            {
                var exists = await _organizationRepository.ExistsAgentByCodeAsync(agentCode, CurrentOrganizationId);
                return Ok(new { exists = exists });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if agent exists by code: {AgentCode}", agentCode);
                return ServerError("The agent could not be checked.");
            }
        }

        #endregion

        #region Post

        [HttpPost("agent")]
        public async Task<IActionResult> CreateAgent([FromBody] CreateAgentDto dto)
        {
            if (dto == null)
                return BadRequest("Agent information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                // Check if AgentCode already exists
                if (await _organizationRepository.ExistsAgentByCodeAsync(dto.AgentCode, CurrentOrganizationId))
                    return Conflict("This agent code already exists. Please enter a different one.");

                var agent = dto.ToModel(CurrentUser);
                var createdAgent = await _organizationRepository.CreateAgentAsync(agent);

                var response = new AgentResponseDto(createdAgent);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating agent");
                return ServerError("The agent could not be saved.");
            }
        }

        #endregion

        #region Put

        [HttpPut("agent")]
        public async Task<IActionResult> UpdateAgent([FromBody] UpdateAgentDto dto)
        {
            if (dto == null)
                return BadRequest("Agent information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                // Check if agent exists
                var existingAgent = await _organizationRepository.GetAgentByIdAsync(dto.AgentId, CurrentOrganizationId);
                if (existingAgent == null)
                    return NotFound("The agent could not be found. Please refresh the page and try again.");

                // Check if AgentCode is being changed and if the new code already exists
                if (existingAgent.AgentCode != dto.AgentCode)
                {
                    if (await _organizationRepository.ExistsAgentByCodeAsync(dto.AgentCode, CurrentOrganizationId))
                        return Conflict("This agent code already exists. Please enter a different one.");
                }

                var agent = dto.ToModel(CurrentUser);
                var updatedAgent = await _organizationRepository.UpdateAgentByIdAsync(agent);
                return Ok(new AgentResponseDto(updatedAgent));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating agent: {AgentId}", dto.AgentId);
                return ServerError("The agent could not be saved.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("agent/{agentId}")]
        public async Task<IActionResult> DeleteAgentByIdAsync(Guid agentId)
        {
            if (agentId == Guid.Empty)
                return BadRequest("Agent is required.");

            try
            {
                // Check if agent exists
                var agent = await _organizationRepository.GetAgentByIdAsync(agentId, CurrentOrganizationId);
                if (agent == null)
                    return NotFound("The agent could not be found. Please refresh the page and try again.");

                await _organizationRepository.DeleteAgentByIdAsync(agentId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting agent: {AgentId}", agentId);
                return ServerError("The agent could not be deleted.");
            }
        }

        #endregion

    }
}
