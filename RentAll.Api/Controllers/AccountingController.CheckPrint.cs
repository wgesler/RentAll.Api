using RentAll.Api.Dtos.Accounting.CheckPrint;

namespace RentAll.Api.Controllers;

public partial class AccountingController
{
    #region Post

    [HttpPost("check-print/assign-numbers")]
    public async Task<IActionResult> AssignCheckNumbers([FromBody] AssignCheckNumbersDto dto)
    {
        if (dto == null)
            return BadRequest("Check print information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid check print data.");

        try
        {
            var result = await _accountingManager.AssignCheckNumbersAsync(CurrentOrganizationId, dto.OfficeId, dto.BankAccountId, dto.StartingCheckNumber, dto.JournalEntryIds, CurrentUser);
            if (result.ErrorMessage != null)
                return result.IsNotFound ? NotFound(result.ErrorMessage) : BadRequest(result.ErrorMessage);

            var assignments = result.Assignments.Select(assignment => new CheckPrintAssignmentDto(assignment.JournalEntryId, assignment.CheckNumber));
            return Ok(new AssignCheckNumbersResponseDto(assignments, result.NextCheckNumber));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning check numbers for office: {OfficeId}", dto.OfficeId);
            return ServerError("The check numbers could not be assigned.");
        }
    }

    #endregion
}
