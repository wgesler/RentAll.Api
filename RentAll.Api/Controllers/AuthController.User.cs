using RentAll.Api.Dtos.Users;
using RentAll.Domain.Helpers;

namespace RentAll.Api.Controllers;

public partial class AuthController
{
    #region Get
    [HttpGet("user")]
    public async Task<IActionResult> GetUsersByOrganizationIdAsync()
    {
        try
        {
            var users = await _userRepository.GetUsersByOrganizationIdAsync(CurrentOrganizationId);
            var response = users.Select(u => new UserResponseDto(u)).ToList();
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all users");
            return ServerError("The users could not be loaded.");
        }
    }

    [HttpGet("user/activity")]
    public async Task<IActionResult> GetUserActivityByOrganizationAsync()
    {
        if (!IsAdmin() && !IsSuperAdmin())
            return Unauthorized("You are not authorized to view user activity. Please contact your administrator.");

        try
        {
            var users = await _userRepository.GetUsersByOrganizationIdAsync(CurrentOrganizationId);
            var response = users
                .Select(user => new UserActivityResponseDto(user))
                .OrderBy(user => user.FullName)
                .ToList();
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user activity");
            return ServerError("The user activity could not be loaded.");
        }
    }

    [HttpGet("user/role/{roletype}")]
    public async Task<IActionResult> GetUsersByRoleAsync(string roletype)
    {
        try
        {
            var users = await _userRepository.GetUsersByRoleTypeAsync(CurrentOrganizationId, roletype);
            var response = users.Select(u => new UserResponseDto(u)).ToList();
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all users");
            return ServerError("The users could not be loaded.");
        }
    }

    [HttpGet("user/{UserId:guid}")]
    public async Task<IActionResult> GetUserByIdAsync(Guid UserId)
    {
        if (UserId == Guid.Empty)
            return BadRequest("User is required.");

        if (CurrentOrganizationId == SuperAdminOrganizationId && !IsSuperAdmin())
            return Unauthorized("You are not authorized to view users in other organizations. Please contact your administrator.");

        try
        {
            var user = IsSuperAdmin()
                ? await _userRepository.GetUserByIdAsync(UserId)
                : await _userRepository.GetUserByIdsAsync(UserId, CurrentOrganizationId);
            if (user == null)
                return NotFound("The user could not be found. Please refresh the page and try again.");

            var response = new UserResponseDto(user);
            response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(user.OrganizationId, null, user.ProfilePath, ImageType.Profiles);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user by ID: {UserId}", UserId);
            return ServerError("The user could not be loaded.");
        }
    }
    #endregion

    #region Post
    [HttpPost("user")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
    {
        if (dto == null)
            return BadRequest("User information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid || !IsValidEmail(dto.Email))
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            if (await _userRepository.ExistsByEmailAsync(dto.Email))
                return Conflict("This email already exists. Please enter a different one.");

            var passwordHash = _passwordHasher.HashPassword(dto.Password);
            var user = dto.ToModel(passwordHash, CurrentUser);
            user.AbleToChangeRoles = IsSuperAdmin() && dto.AbleToChangeRoles;

            user.ProfilePath = await _fileAttachmentHelper.SaveImageIfPresentAsync(dto.OrganizationId, await ResolveProfileOfficeNameAsync(dto.OrganizationId, user.DefaultOfficeId), dto.FileDetails, ImageType.Profiles);

            var createdUser = await _userRepository.CreateAsync(user);
            var response = new UserResponseDto(createdUser);
            response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(createdUser.OrganizationId, null, createdUser.ProfilePath, ImageType.Profiles);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating user");
            return ServerError("The user could not be saved.");
        }
    }
    #endregion

    #region Put
    [HttpPut("user")]
    public async Task<IActionResult> UpdateUser([FromBody] UpdateUserDto dto)
    {
        if (dto == null)
            return BadRequest("User information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid || !IsValidEmail(dto.Email))
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var existingUser = await _userRepository.GetUserByIdAsync(dto.UserId);
            if (existingUser == null)
                return NotFound("The user could not be found. Please refresh the page and try again.");
            if (existingUser.UserId != CurrentUser && !CanEditDefaultOrgAdmin(existingUser))
                return StatusCode(StatusCodes.Status403Forbidden, "Only SuperAdmin can edit the default organization admin.");

            if (!IsSuperAdmin() && dto.OrganizationId != CurrentOrganizationId)
                return Unauthorized("You are not authorized to update users for this organization. Please contact your administrator.");

            // The default admin can switch its own roles; keeping its email and active state means it can always switch back.
            var isDefaultAdminSelf = existingUser.UserId == CurrentUser && DefaultOrgAdmin.IsDefaultOrgAdmin(existingUser);
            if (isDefaultAdminSelf && !IsSuperAdmin() && (!dto.IsActive || !string.Equals(existingUser.Email, dto.Email, StringComparison.OrdinalIgnoreCase)))
                return BadRequest("The default organization admin cannot change its own email or deactivate itself.");

            if (existingUser.UserId == CurrentUser && existingUser.AbleToChangeRoles && !IsSuperAdmin() && !dto.IsActive)
                return BadRequest("You cannot deactivate your own user.");

            if (existingUser.Email != dto.Email && await _userRepository.ExistsByEmailAsync(dto.Email))
                return Conflict("This email already exists. Please enter a different one.");

            string? passwordHash;
            if (CurrentUserGroups.Contains("Admin") && dto.Password != null)
                passwordHash = _passwordHasher.HashPassword(dto.Password);
            else
                passwordHash = existingUser.PasswordHash;

            var user = dto.ToModel(dto, passwordHash, CurrentUser);
            user.ContactId = dto.ContactId ?? existingUser.ContactId;
            user.AbleToChangeRoles = IsSuperAdmin() ? dto.AbleToChangeRoles : existingUser.AbleToChangeRoles;

            user.ProfilePath = await _fileAttachmentHelper.ResolveImagePathForUpdateAsync(
                dto.OrganizationId, await ResolveProfileOfficeNameAsync(dto.OrganizationId, user.DefaultOfficeId), dto.FileDetails, ImageType.Profiles, existingUser.ProfilePath, dto.ProfilePath);

            var updatedUser = await _userRepository.UpdateByIdAsync(user);
            var response = new UserResponseDto(updatedUser);
            response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(updatedUser.OrganizationId, null, updatedUser.ProfilePath, ImageType.Profiles);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user: {UserId}", dto.UserId);
            return ServerError("The user could not be saved.");
        }
    }
    #endregion

    #region Delete
    [HttpDelete("user/{userId}")]
    public async Task<IActionResult> DeleteUserByIdAsync(Guid userId)
    {
        if (userId == Guid.Empty)
            return BadRequest("User is required.");

        try
        {
            // Check if user exists then check/delete logo
            var existingUser = await _userRepository.GetUserByIdAsync(userId);
            if (existingUser != null && !CanEditDefaultOrgAdmin(existingUser))
                return Unauthorized("You are not authorized to delete the default organization admin. Please contact your administrator.");
            if (existingUser != null && !string.IsNullOrWhiteSpace(existingUser.ProfilePath))
                await _fileService.DeleteImageAsync(existingUser.OrganizationId, await ResolveProfileOfficeNameAsync(existingUser.OrganizationId, existingUser.DefaultOfficeId), existingUser.ProfilePath, ImageType.Profiles);

            await _userRepository.DeleteUserByIdAsync(userId);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting user: {UserId}", userId);
            return ServerError("The user could not be deleted.");
        }
    }

    #endregion

    private async Task<string?> ResolveProfileOfficeNameAsync(Guid organizationId, int? officeId)
    {
        if (officeId is not > 0)
            return null;

        var office = await _organizationRepository.GetOfficeByIdAsync(officeId.Value, organizationId);
        return office?.Name;
    }

    private bool CanEditDefaultOrgAdmin(User user) => IsSuperAdmin() || !DefaultOrgAdmin.IsDefaultOrgAdmin(user);
}
