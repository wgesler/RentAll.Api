using RentAll.Api.Dtos.Accounting.Transfers;

namespace RentAll.Api.Controllers;

public partial class AccountingController
{
    #region Get

    [HttpPost("transfer/search")]
    public async Task<IActionResult> SearchTransfers([FromBody] GetTransfersDto dto)
    {
        if (dto == null)
            return BadRequest("Transfer search criteria is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var criteria = dto.ToCriteria(CurrentOrganizationId);
            var records = await _accountingRepository.GetTransfersByCriteriaAsync(criteria);
            var response = records.Select(o => new TransferResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching transfers");
            return ServerError("The transfers could not be loaded.");
        }
    }

    [HttpGet("transfer")]
    public async Task<IActionResult> GetAllTransfers()
    {
        try
        {
            var records = await _accountingRepository.GetTransfersByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
            var response = records.Select(o => new TransferResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting transfers");
            return ServerError("The transfers could not be loaded.");
        }
    }

    [HttpGet("transfer/office/{officeId:int}")]
    public async Task<IActionResult> GetTransfersByOfficeId(int officeId)
    {
        if (officeId <= 0)
            return BadRequest("Office is required.");

        try
        {
            var officeAccess = officeId.ToString();
            var records = await _accountingRepository.GetTransfersByOfficeIdsAsync(CurrentOrganizationId, officeAccess);
            var response = records.Select(o => new TransferResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting transfers");
            return ServerError("The transfers could not be loaded.");
        }
    }

    [HttpGet("transfer/property/{propertyId:guid}")]
    public async Task<IActionResult> GetTransfersByPropertyId(Guid propertyId)
    {
        if (propertyId == Guid.Empty)
            return BadRequest("Property is required.");

        try
        {
            var records = await _accountingRepository.GetTransfersByPropertyIdAsync(propertyId, CurrentOrganizationId, CurrentOfficeAccess);
            var response = records.Select(o => new TransferResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting transfers for property: {PropertyId}", propertyId);
            return ServerError("The transfers could not be loaded.");
        }
    }

    [HttpGet("transfer/{transferId:guid}")]
    public async Task<IActionResult> GetTransferById(Guid transferId)
    {
        if (transferId == Guid.Empty)
            return BadRequest("Transfer is required.");

        try
        {
            var record = await _accountingRepository.GetTransferByIdAsync(transferId, CurrentOrganizationId);
            if (record == null)
                return NotFound("The transfer could not be found. Please refresh the page and try again.");

            var response = await MapTransferResponseAsync(record);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting transfer by ID: {TransferId}", transferId);
            return ServerError("The transfer could not be loaded.");
        }
    }

    [HttpPost("transfer/deposit-allocation")]
    public async Task<IActionResult> ResolveTransferDepositAllocations([FromBody] GetTransferDepositAllocationsDto dto)
    {
        if (dto == null)
            return BadRequest("Transfer deposit allocation criteria is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var allocations = await _accountingManager.ResolveTransferDepositAllocationsAsync(CurrentOrganizationId, dto.OfficeId, dto.ToRequestItems());
            var response = allocations.Select(allocation => new TransferDepositAllocationResponseDto(allocation)).ToList();
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Error resolving transfer deposit allocations");
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resolving transfer deposit allocations");
            return ServerError("The transfer deposits could not be loaded.");
        }
    }

    [HttpGet("transfer/{transferId:guid}/report-line-allocations")]
    public async Task<IActionResult> GetTransferReportLineAllocations(Guid transferId)
    {
        if (transferId == Guid.Empty)
            return BadRequest("Transfer is required.");

        try
        {
            var allocations = await _accountingManager.ResolveTransferReportLineAllocationsAsync(CurrentOrganizationId, transferId);
            var response = allocations.Select(allocation => new TransferReportLineAllocationResponseDto(allocation)).ToList();
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resolving transfer report line allocations: {TransferId}", transferId);
            return ServerError(ex.Message);
        }
    }

    #endregion

    #region Post

    [HttpPost("transfer")]
    public async Task<IActionResult> CreateTransfer([FromBody] CreateTransferDto dto)
    {
        if (dto == null)
            return BadRequest("Transfer information is required.");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("You do not have access to this organization. Please contact your administrator.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        var periodCheck = await RefuseIfAccountingPeriodClosedAsync(_accountingRepository, CurrentOrganizationId, dto.OfficeId, dto.AccountingPeriod, "create the transfer");
        if (periodCheck != null)
            return periodCheck;

        try
        {
            var transferCode = await _organizationManager.GenerateEntityCodeAsync(dto.OrganizationId, EntityType.Transfer);
            if (string.IsNullOrWhiteSpace(transferCode))
                return ServerError("The transfer number could not be created.");

            var transfer = dto.ToModel(transferCode, CurrentUser);
            var created = await _accountingManager.CreateTransferAsync(transfer, CurrentUser);

            var response = await MapTransferResponseAsync(created);
            return Ok(response);
        }
        catch (Exception ex)
        {
            return ServerErrorFromException(ex, "CreateTransfer", "The transfer could not be saved.", dto.OfficeId);
        }
    }

    [HttpPost("transfer/{transferId:guid}/post-report")]
    public async Task<IActionResult> PostTransferReport(Guid transferId)
    {
        if (transferId == Guid.Empty)
            return BadRequest("Transfer is required.");

        try
        {
            var existing = await _accountingRepository.GetTransferByIdAsync(transferId, CurrentOrganizationId);
            if (existing == null)
                return NotFound("The transfer could not be found. Please refresh the page and try again.");

            var hardClosedResult = RefuseIfDocumentHardClosed(existing.PostingStatusId, "transfer");
            if (hardClosedResult != null)
                return hardClosedResult;

            var periodCheck = await RefuseIfAccountingPeriodClosedAsync(
                _accountingRepository,
                CurrentOrganizationId,
                existing.OfficeId,
                existing.AccountingPeriod,
                "post the transfer report");
            if (periodCheck != null)
                return periodCheck;

            var updated = await _accountingManager.PostTransferReportAsync(transferId, CurrentOrganizationId, CurrentUser);
            return Ok(await MapTransferResponseAsync(updated));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Error posting transfer report: {TransferId}", transferId);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error posting transfer report: {TransferId}", transferId);
            return ServerError(ex.Message);
        }
    }

    #endregion

    #region Put

    [HttpPut("transfer")]
    public async Task<IActionResult> UpdateTransfer([FromBody] UpdateTransferDto dto)
    {
        if (dto == null)
            return BadRequest("Transfer information is required.");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("You do not have access to this organization. Please contact your administrator.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var existing = await _accountingRepository.GetTransferByIdAsync(dto.TransferId, CurrentOrganizationId);
            if (existing == null)
                return NotFound("The transfer could not be found. Please refresh the page and try again.");

            var postingStatusCheck = RefuseIfDocumentUpdateNotAllowed(existing.PostingStatusId, "transfer");
            if (postingStatusCheck != null)
                return postingStatusCheck;

            var transfer = dto.ToModel(CurrentUser);
            var updated = await _accountingManager.UpdateTransferAsync(transfer, CurrentUser);
            var response = await MapTransferResponseAsync(updated);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating transfer: {TransferId}", dto.TransferId);
            return ServerError("The transfer could not be saved.");
        }
    }

    #endregion

    #region Delete

    [HttpDelete("transfer/{transferId:guid}")]
    public async Task<IActionResult> DeleteTransferById(Guid transferId)
    {
        if (transferId == Guid.Empty)
            return BadRequest("Transfer is required.");

        try
        {
            var transfer = await _accountingRepository.GetTransferByIdAsync(transferId, CurrentOrganizationId);
            if (transfer == null)
                return NotFound("The transfer could not be found. Please refresh the page and try again.");

            var postingStatusCheck = RefuseIfDocumentDeleteNotAllowed(transfer.PostingStatusId, "transfer");
            if (postingStatusCheck != null)
                return postingStatusCheck;

            await _accountingManager.DeleteTransferAsync(transferId, CurrentOrganizationId, CurrentUser);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting transfer: {TransferId}", transferId);
            return ServerError("The transfer could not be deleted.");
        }
    }

    #endregion

    private async Task<TransferResponseDto> MapTransferResponseAsync(Transfer transfer)
    {
        await _accountingManager.EnrichTransferSplitsForDisplayAsync(transfer);
        return new TransferResponseDto(transfer);
    }
}
