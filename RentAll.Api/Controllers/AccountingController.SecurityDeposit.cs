namespace RentAll.Api.Controllers;

public partial class AccountingController
{
    #region Get

    [HttpGet("security-deposit/unreturned")]
    public async Task<IActionResult> GetUnreturnedSecurityDepositsAsync([FromQuery] int? officeId = null, [FromQuery] bool includeCompleted = false)
    {
        try
        {
            var result = await _accountingManager.GetUnreturnedSecurityDepositsAsync(
                CurrentOrganizationId,
                CurrentOfficeAccess,
                officeId,
                includeCompleted);
            return Ok(new UnreturnedSecurityDepositsResponseDto(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unreturned security deposits");
            return ServerError("An error occurred while retrieving unreturned security deposits");
        }
    }

    [HttpGet("security-deposit/{reservationId:guid}/detail")]
    public async Task<IActionResult> GetSecurityDepositDetailAsync(Guid reservationId)
    {
        try
        {
            var result = await _accountingManager.GetSecurityDepositDetailAsync(
                reservationId,
                CurrentOrganizationId,
                CurrentOfficeAccess);
            return Ok(new SecurityDepositDetailResponseDto(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting security deposit detail for reservation: {ReservationId}", reservationId);
            return ServerError(ex.Message);
        }
    }

    [HttpGet("security-deposit/{reservationId:guid}/undo-preview")]
    public async Task<IActionResult> GetSecurityDepositUndoPreviewAsync(Guid reservationId)
    {
        try
        {
            var result = await _accountingManager.GetSecurityDepositUndoPreviewAsync(reservationId, CurrentOrganizationId);
            return Ok(new SecurityDepositUndoPreviewResponseDto(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting security deposit undo preview for reservation: {ReservationId}", reservationId);
            return ServerError(ex.Message);
        }
    }

    #endregion

    #region Put

    [HttpPut("security-deposit/return")]
    public async Task<IActionResult> ApplySecurityDepositReturnAsync([FromBody] SecurityDepositReturnRequestDto dto)
    {
        if (dto == null)
            return BadRequest("Security deposit return data is required");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            var updatedReservation = await _accountingManager.ApplySecurityDepositReturnAsync(
                dto.ReservationId,
                CurrentOrganizationId,
                CurrentOfficeAccess,
                dto.ChartOfAccountId,
                dto.Description,
                dto.Amount,
                dto.PaymentDate,
                (PaymentType)dto.PaymentTypeId,
                CurrentUser);

            var response = new ReservationResponseDto(updatedReservation);
            response.HasCardOnFile = (await _paymentGatewayManager.GetChargeableCardsAsync(updatedReservation, null)).Count > 0;
            response.HasBankOnFile = (await _paymentGatewayManager.GetBankOnFileAsync(updatedReservation, null)).BankId is > 0;
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error returning security deposit for reservation: {ReservationId}", dto.ReservationId);
            return ServerError("An error occurred while returning the security deposit");
        }
    }

    [HttpPut("security-deposit/{reservationId:guid}/payment-processed")]
    public async Task<IActionResult> SetSecurityDepositPaymentProcessedAsync(Guid reservationId, [FromBody] SecurityDepositPaymentProcessedRequestDto dto)
    {
        if (dto == null)
            return BadRequest("Payment processed data is required");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid payment processed data");

        if (!HasAnyUserGroup(RoleType.SuperAdmin, RoleType.Admin, RoleType.OfficeAdmin, RoleType.Accounting, RoleType.AccountingAdmin))
            return Unauthorized("You are not authorized to update payment processed.");

        try
        {
            await _accountingManager.SetSecurityDepositPaymentProcessedAsync(reservationId, CurrentOrganizationId, dto.PaymentProcessed, CurrentUser);
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting payment processed for reservation: {ReservationId}", reservationId);
            return ServerError(ex.Message);
        }
    }

    [HttpPut("security-deposit/{reservationId:guid}/undo")]
    public async Task<IActionResult> UndoSecurityDepositAsync(Guid reservationId)
    {
        try
        {
            var updatedReservation = await _accountingManager.UndoSecurityDepositAsync(reservationId, CurrentOrganizationId, CurrentOfficeAccess, CurrentUser);
            var response = new ReservationResponseDto(updatedReservation);
            response.HasCardOnFile = (await _paymentGatewayManager.GetChargeableCardsAsync(updatedReservation, null)).Count > 0;
            response.HasBankOnFile = (await _paymentGatewayManager.GetBankOnFileAsync(updatedReservation, null)).BankId is > 0;
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error undoing security deposit for reservation: {ReservationId}", reservationId);
            return ServerError(ex.Message);
        }
    }

    #endregion
}
