using RentAll.Api.Dtos.Accounting.JournalEntries;

namespace RentAll.Api.Controllers;

public partial class AccountingController
{
    #region Journal Entry Sync Jobs
    // Used by the Health screen's fix buttons: start a background job, then poll its status.

    [HttpPost("journal-entry/sync/type/start")]
    public IActionResult StartDocumentTypeJournalEntriesSync([FromBody] StartDocumentTypeJournalEntrySyncRequestDto dto)
    {
        if (dto == null)
            return BadRequest("Request information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        if (!_journalEntrySyncJobManager.IsDocumentTypeSyncSupported(dto.SyncType))
            return BadRequest("This sync type is not available.");

        var officeIds = ResolveRequestedOfficeIds(new SyncJournalEntriesRequestDto { OfficeIds = dto.OfficeIds });
        if (string.IsNullOrWhiteSpace(officeIds))
            return Forbid();

        var jobId = _journalEntrySyncJobManager.StartDocumentTypeSync(CurrentOrganizationId, officeIds, CurrentUser, dto.SyncType, dto.ResolveDocumentIds(), dto.PaymentKindId, dto.HealthFix);
        return Ok(new StartJournalEntrySyncJobResponseDto { JobId = jobId });
    }

    [HttpPost("journal-entry/sync/document-links-repair/start")]
    public IActionResult StartDocumentLinksRepair([FromBody] SyncJournalEntriesRequestDto dto)
    {
        if (dto == null)
            return BadRequest("Request information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        var officeIds = ResolveRequestedOfficeIds(dto);
        if (string.IsNullOrWhiteSpace(officeIds))
            return Forbid();

        var jobId = _journalEntrySyncJobManager.StartDocumentLinksRepair(CurrentOrganizationId, officeIds, CurrentUser);
        return Ok(new StartJournalEntrySyncJobResponseDto { JobId = jobId });
    }

    [HttpGet("journal-entry/sync/all/status/{jobId}")]
    public IActionResult GetAllJournalEntriesSyncStatus(string jobId)
    {
        if (string.IsNullOrWhiteSpace(jobId))
            return BadRequest("Sync job is required.");

        var status = _journalEntrySyncJobManager.GetJobStatus(jobId.Trim());
        if (status == null)
            return NotFound("The sync job could not be found.");

        return Ok(new JournalEntrySyncJobStatusDto(status));
    }

    // The offices asked for, limited to the ones this user can access (all of them when none are asked for).
    private string ResolveRequestedOfficeIds(SyncJournalEntriesRequestDto dto)
    {
        var allowedOfficeIds = (CurrentOfficeAccess ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(value => int.TryParse(value, out var id) ? id : 0)
            .Where(id => id > 0)
            .ToHashSet();

        if (allowedOfficeIds.Count == 0)
            return string.Empty;

        var requestedOfficeIds = (dto.OfficeIds ?? Array.Empty<int>())
            .Where(id => id > 0)
            .ToHashSet();

        if (requestedOfficeIds.Count == 0)
            return string.Join(',', allowedOfficeIds.OrderBy(id => id));

        var scopedOfficeIds = requestedOfficeIds
            .Where(allowedOfficeIds.Contains)
            .OrderBy(id => id)
            .ToList();

        return string.Join(',', scopedOfficeIds);
    }
    #endregion
}
