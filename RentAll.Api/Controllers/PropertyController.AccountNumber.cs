namespace RentAll.Api.Controllers;

public partial class PropertyController
{
    [HttpGet("property-agreement/{propertyId:guid}/account-number")]
    public async Task<IActionResult> GetAgreementAccountNumberAsync(Guid propertyId)
    {
        if (propertyId == Guid.Empty)
            return BadRequest("Property is required.");

        try
        {
            var property = await _propertyRepository.GetPropertyByIdAsync(propertyId, CurrentOrganizationId);
            if (property == null)
                return NotFound("The property could not be found. Please refresh the page and try again.");

            var agreement = await _propertyRepository.GetPropertyAgreementByPropertyIdAsync(propertyId);
            if (agreement == null)
                return NotFound("The property agreement could not be found. Please refresh the page and try again.");

            var accountNumber = await _propertyManager.RevealAgreementAccountNumberAsync(agreement);
            return Ok(new AccountNumberRevealResponseDto { AccountNumber = accountNumber });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error decrypting account number for property agreement {PropertyId}", propertyId);
            return ServerError("The account number could not be loaded.");
        }
    }
}
