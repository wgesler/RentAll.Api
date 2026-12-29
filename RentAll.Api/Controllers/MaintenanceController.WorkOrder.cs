using RentAll.Api.Dtos.Maintenances.WorkOrders;

namespace RentAll.Api.Controllers;

public partial class MaintenanceController
{
    #region Get
    [HttpPost("work-order/search")]
    public async Task<IActionResult> SearchWorkOrders([FromBody] GetWorkOrdersDto dto)
    {
        if (dto == null)
            return BadRequest("Work order search criteria is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var criteria = dto.ToCriteria(CurrentOrganizationId);
            var records = await _maintenanceRepository.GetWorkOrdersByCriteriaAsync(criteria);
            var response = records.Select(o => new WorkOrderResponseDto(o)).ToList();
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching work orders");
            return ServerError("The work orders could not be loaded.");
        }
    }

    [HttpGet("work-order")]
    public async Task<IActionResult> GetAllWorkOrders()
    {
        try
        {
            var records = await _maintenanceRepository.GetWorkOrdersByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
            var response = records.Select(o => new WorkOrderResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting work orders");
            return ServerError("The work orders could not be loaded.");
        }
    }

    [HttpGet("work-order/office/{officeId:int}")]
    public async Task<IActionResult> GetWorkOrdersByOfficeId(int officeId)
    {
        if (officeId <= 0)
            return BadRequest("Office is required.");

        try
        {
            var officeAccess = officeId.ToString();
            var records = await _maintenanceRepository.GetWorkOrdersByOfficeIdsAsync(CurrentOrganizationId, officeAccess);
            var response = records.Select(o => new WorkOrderResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting work orders");
            return ServerError("The work orders could not be loaded.");
        }
    }

    [HttpGet("work-order/property/{propertyId:guid}")]
    public async Task<IActionResult> GetWorkOrdersByPropertyId(Guid propertyId)
    {
        if (propertyId == Guid.Empty)
            return BadRequest("Property is required.");

        try
        {
            var records = await _maintenanceRepository.GetWorkOrdersByPropertyIdAsync(propertyId, CurrentOrganizationId, CurrentOfficeAccess);
            var response = records.Select(o => new WorkOrderResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting work orders for property: {PropertyId}", propertyId);
            return ServerError("The work orders could not be loaded.");
        }
    }

    [HttpGet("work-order/{workOrderId:guid}")]
    public async Task<IActionResult> GetWorkOrderById(Guid workOrderId)
    {
        if (workOrderId == Guid.Empty)
            return BadRequest("Work order is required.");

        try
        {
            var record = await _maintenanceRepository.GetWorkOrderByIdAsync(workOrderId, CurrentOrganizationId);
            if (record == null)
                return NotFound("The work order could not be found. Please refresh the page and try again.");

            return Ok(new WorkOrderResponseDto(record));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting work order by ID: {WorkOrderId}", workOrderId);
            return ServerError("The work order could not be loaded.");
        }
    }
    #endregion

    #region Post
    [HttpPost("work-order")]
    public async Task<IActionResult> CreateWorkOrder([FromBody] CreateWorkOrderDto dto)
    {
        if (dto == null)
            return BadRequest("Work order information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        var accountingPeriod = dto.AccountingPeriod == default
            ? new DateOnly(dto.WorkOrderDate.Year, dto.WorkOrderDate.Month, 1)
            : dto.AccountingPeriod;
        var periodCheck = await RefuseIfAccountingPeriodClosedAsync(_accountingRepository, CurrentOrganizationId, dto.OfficeId, accountingPeriod, "create the work order");
        if (periodCheck != null)
            return periodCheck;

        try
        {
            var workOrder = dto.ToModel(CurrentUser);
            var created = await _accountingManager.CreateWorkOrderAsync(workOrder, CurrentUser);

            return Ok(new WorkOrderResponseDto(created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating work order");
            return ServerError("The work order could not be saved.");
        }
    }
    #endregion

    #region Put
    [HttpPut("work-order")]
    public async Task<IActionResult> UpdateWorkOrder([FromBody] UpdateWorkOrderDto dto)
    {
        if (dto == null)
            return BadRequest("Work order information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var existing = await _maintenanceRepository.GetWorkOrderByIdAsync(dto.WorkOrderId, CurrentOrganizationId);
            if (existing == null)
                return NotFound("The work order could not be found. Please refresh the page and try again.");

            var postingStatusCheck = RefuseIfDocumentUpdateNotAllowed(existing.PostingStatusId, "work order");
            if (postingStatusCheck != null)
                return postingStatusCheck;

            var workOrder = dto.ToModel(CurrentUser);

            var updated = await _accountingManager.UpdateWorkOrderAsync(workOrder, CurrentUser);

            return Ok(new WorkOrderResponseDto(updated));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating work order: {WorkOrderId}", dto.WorkOrderId);
            return ServerError("The work order could not be saved.");
        }
    }
    #endregion

    #region Delete
    [HttpDelete("work-order/{workOrderId:guid}")]
    public async Task<IActionResult> DeleteWorkOrderByIdAsync(Guid workOrderId)
    {
        if (workOrderId == Guid.Empty)
            return BadRequest("Work order is required.");

        try
        {
            var existing = await _maintenanceRepository.GetWorkOrderByIdAsync(workOrderId, CurrentOrganizationId);
            if (existing == null)
                return NotFound("The work order could not be found. Please refresh the page and try again.");

            var postingStatusCheck = RefuseIfDocumentDeleteNotAllowed(existing.PostingStatusId, "work order");
            if (postingStatusCheck != null)
                return postingStatusCheck;

            await _accountingManager.DeleteWorkOrderAsync(workOrderId, CurrentOrganizationId, CurrentUser);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting work order: {WorkOrderId}", workOrderId);
            return ServerError("The work order could not be deleted.");
        }
    }

    #endregion
}
