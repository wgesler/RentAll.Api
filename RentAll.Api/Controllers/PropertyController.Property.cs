
namespace RentAll.Api.Controllers
{
    public partial class PropertyController
    {

        #region Get

        [HttpGet("list")]
        public async Task<IActionResult> GetList()
        {
            try
            {
                // Get the property summary for the list of properties
                var list = await _propertyRepository.GetPropertyListByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var response = list.Select(p => new PropertyListResponseDto(p));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting properties list");
                return ServerError("The properties could not be loaded.");
            }
        }

        [HttpGet("active-list")]
        public async Task<IActionResult> GetActiveList()
        {
            try
            {
                // Get the property summary for the list of properties
                var list = await _propertyRepository.GetPropertyActiveListByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var response = list.Select(p => new PropertyListResponseDto(p));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting properties list");
                return ServerError("The properties could not be loaded.");
            }
        }

        [HttpGet("codes")]
        public async Task<IActionResult> GetActiveCodesByOfficeIds()
        {
            try
            {
                var list = await _propertyRepository.GetPropertyActiveCodesByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var response = list.Select(p => new PropertyCodeResponseDto(p));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting property codes list");
                return ServerError("The properties could not be loaded.");
            }
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetPropertiesByUserSelection(Guid userId)
        {
            if (CurrentUser == Guid.Empty || CurrentUser != userId)
                return Unauthorized();

            try
            {
                var properties = await _propertyRepository.GetPropertyListBySelectionCriteriaAsync(CurrentUser, CurrentOrganizationId, CurrentOfficeAccess);
                var response = properties.Select(p => new PropertyListResponseDto(p));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting properties by selection criteria for user: {UserId}", CurrentUser);
                return ServerError("The properties could not be loaded.");
            }
        }

        [HttpGet("user/{userId}/active")]
        public async Task<IActionResult> GetActivePropertiesByUserSelection(Guid userId)
        {
            if (CurrentUser == Guid.Empty || CurrentUser != userId)
                return Unauthorized();

            try
            {
                var properties = await _propertyRepository.GetActivePropertyListBySelectionCriteriaAsync(CurrentUser, CurrentOrganizationId, CurrentOfficeAccess);
                var response = properties.Select(p => new PropertyListResponseDto(p));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting properties by selection criteria for user: {UserId}", CurrentUser);
                return ServerError("The properties could not be loaded.");
            }
        }

        [HttpGet("owner/{ownerId}")]
        public async Task<IActionResult> GetPropertiesByOwnerId(Guid ownerId)
        {
            if (CurrentUser == Guid.Empty)
                return Unauthorized();

            try
            {
                if (ownerId == Guid.Empty)
                    return Ok(Enumerable.Empty<PropertyListResponseDto>());

                var properties = await _propertyRepository.GetPropertyListByOwnerIdAsync(ownerId, CurrentOrganizationId, CurrentOfficeAccess);
                var response = properties.Select(p => new PropertyListResponseDto(p));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting properties by selection criteria for user: {UserId}", CurrentUser);
                return ServerError("The properties could not be loaded.");
            }
        }

        [HttpGet("{propertyId}")]
        public async Task<IActionResult> GetById(Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property is required.");

            try
            {
                var property = await _propertyRepository.GetPropertyByIdAsync(propertyId, CurrentOrganizationId);
                if (property == null)
                    return NotFound("The property could not be found. Please refresh the page and try again.");

                return Ok(new PropertyResponseDto(property));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting property by ID: {PropertyId}", propertyId);
                return ServerError("The property could not be loaded.");
            }
        }

        [HttpGet("selection/{userId}")]
        public async Task<IActionResult> GetPropertySelection(Guid userId)
        {
            if (CurrentUser == Guid.Empty || CurrentUser != userId)
                return Unauthorized();

            try
            {
                var selection = await _propertyRepository.GetPropertySelectionByUserIdAsync(CurrentUser);
                if (selection == null)
                    return Ok();

                return Ok(new PropertySelectionResponseDto(selection));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting property selection for user: {UserId}", CurrentUser);
                return ServerError("Your property selection could not be loaded.");
            }
        }

        [HttpGet("{propertyId}/calendar/subscription-url")]
        public IActionResult GetCalendarSubscriptionUrl(Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property is required.");

            try
            {
                var configuredBaseUrl = _appSettings.PublicApiBaseUrl;
                var fallbackBaseUrl = $"{Request.Scheme}://{Request.Host}";

                var baseUrl = !string.IsNullOrWhiteSpace(configuredBaseUrl)
                    ? configuredBaseUrl.Trim().TrimEnd('/') : fallbackBaseUrl;

                var subscriptionUrl = _calendarManager.GeneratePropertyCalendarSubscriptionUrl(propertyId, CurrentOrganizationId, baseUrl);
                return Ok(new { configuredBaseUrl, fallbackBaseUrl, finalBaseUrl = baseUrl, subscriptionUrl });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating calendar subscription URL for property: {PropertyId}", propertyId);
                return ServerError("The calendar link could not be created.");
            }
        }
        #endregion

        #region Post

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreatePropertyDto dto)
        {
            if (dto == null)
                return BadRequest("Property information is required.");

            if (!ModelState.IsValid)
                return BadRequest("Invalid request data.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                // Check if PropertyCode already exists
                if (await _propertyRepository.ExistsByPropertyCodeAsync(dto.PropertyCode, CurrentOrganizationId))
                    return Conflict("This property code already exists. Please enter a different one.");

                var property = dto.ToModel(CurrentUser);
                var createdProperty = await _propertyRepository.CreateAsync(property);

                var response = new PropertyResponseDto(createdProperty);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating property");
                return ServerError("The property could not be saved.");
            }
        }

        #endregion

        #region Put

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] UpdatePropertyDto dto)
        {
            if (dto == null)
                return BadRequest("Property information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                // Check if property exists
                var existingProperty = await _propertyRepository.GetPropertyByIdAsync(dto.PropertyId, CurrentOrganizationId);
                if (existingProperty == null)
                    return NotFound("The property could not be found. Please refresh the page and try again.");

                // Check if PropertyCode is being changed and if the new code already exists
                if (existingProperty.PropertyCode != dto.PropertyCode)
                {
                    if (await _propertyRepository.ExistsByPropertyCodeAsync(dto.PropertyCode, CurrentOrganizationId))
                        return Conflict("This property code already exists. Please enter a different one.");
                }

                // Check if PropertyOffice is being changed and update associated owners if necessary
                var property = dto.ToModel(CurrentUser);
                property.IsDeleted = existingProperty.IsDeleted;
                if (existingProperty.OfficeId != dto.OfficeId)
                    await _propertyManager.UpdatePropertyOfficeAsync(property, CurrentUser);

                var updatedProperty = await _propertyRepository.UpdateByIdAsync(property);
                return Ok(new PropertyResponseDto(updatedProperty));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating property: {PropertyId}", dto.PropertyId);
                return ServerError("The property could not be saved.");
            }
        }

        [HttpPut("selection")]
        public async Task<IActionResult> PutPropertySelection([FromBody] UpsertPropertySelectionDto dto)
        {
            if (dto == null)
                return BadRequest("Property selection information is required.");

            var (isValid, errorMessage) = dto.IsValid(CurrentUser);
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var selection = dto.ToModel();
                var updatedSelection = await _propertyRepository.UpsertPropertySelectionAsync(selection);
                return Ok(new PropertySelectionResponseDto(updatedSelection));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error upserting property selection for user: {UserId}", CurrentUser);
                return ServerError("Your property selection could not be saved.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("{propertyId}")]
        public async Task<IActionResult> DeletePropertyByIdAsync(Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property is required.");

            try
            {
                await _propertyRepository.DeletePropertyByIdAsync(propertyId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting property: {PropertyId}", propertyId);
                return ServerError("The property could not be deleted.");
            }
        }

        #endregion

    }
}
