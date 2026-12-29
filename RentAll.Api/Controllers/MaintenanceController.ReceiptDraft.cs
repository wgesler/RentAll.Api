using RentAll.Api.Dtos.Maintenances.ReceiptDrafts;
using RentAll.Api.Dtos.Maintenances.Receipts;

namespace RentAll.Api.Controllers;

public partial class MaintenanceController
{
    #region Get
    [HttpPost("receipt-draft/search")]
    public async Task<IActionResult> SearchReceiptDrafts([FromBody] GetReceiptDraftsDto dto)
    {
        if (dto == null)
            return BadRequest("Receipt draft search criteria is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var criteria = dto.ToCriteria(CurrentOrganizationId);
            var records = await _maintenanceRepository.GetReceiptDraftsByCriteriaAsync(criteria);
            var response = records.Select(record => new ReceiptDraftResponseDto(record));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching receipt drafts");
            return ServerError("The receipt drafts could not be loaded.");
        }
    }

    [HttpGet("receipt-draft/{receiptDraftId:guid}")]
    public async Task<IActionResult> GetReceiptDraftById(Guid receiptDraftId)
    {
        if (receiptDraftId == Guid.Empty)
            return BadRequest("Receipt draft is required.");

        try
        {
            var record = await _maintenanceRepository.GetReceiptDraftByIdAsync(receiptDraftId, CurrentOrganizationId);
            if (record == null)
                return NotFound("The receipt draft could not be found. Please refresh the page and try again.");

            var response = new ReceiptDraftResponseDto(record);
            response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(record.OrganizationId, null, record.ReceiptPath, ImageType.Receipts);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting receipt draft by ID: {ReceiptDraftId}", receiptDraftId);
            return ServerError("The receipt draft could not be loaded.");
        }
    }
    #endregion

    #region Post
    [HttpPost("receipt-draft")]
    public async Task<IActionResult> CreateReceiptDraft([FromBody] CreateReceiptDraftDto dto)
    {
        if (dto == null)
            return BadRequest("Receipt draft information is required.");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("You do not have access to this organization. Please contact your administrator.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var draftCode = await _organizationManager.GenerateEntityCodeAsync(dto.OrganizationId, EntityType.ReceiptDraft);
            if (string.IsNullOrWhiteSpace(draftCode))
                return ServerError("The draft number could not be created.");

            var draft = dto.ToModel(draftCode, CurrentUser);
            var office = dto.OfficeId is > 0
                ? await _organizationRepository.GetOfficeByIdAsync(dto.OfficeId.Value, CurrentOrganizationId)
                : null;
            draft.ReceiptPath = await _fileAttachmentHelper.SaveImageIfPresentAsync(dto.OrganizationId, office?.Name, dto.FileDetails, ImageType.Receipts, draftCode);

            var created = await _maintenanceRepository.CreateReceiptDraftAsync(draft);
            var response = new ReceiptDraftResponseDto(created);
            response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(created.OrganizationId, office?.Name, created.ReceiptPath, ImageType.Receipts);
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating receipt draft");
            return ServerError("The receipt draft could not be saved.");
        }
    }

    [HttpPost("receipt-draft/{receiptDraftId:guid}/link/{receiptId:guid}")]
    public async Task<IActionResult> LinkReceiptDraftToReceipt(Guid receiptDraftId, Guid receiptId)
    {
        if (receiptDraftId == Guid.Empty)
            return BadRequest("Receipt draft is required.");

        if (receiptId == Guid.Empty)
            return BadRequest("Receipt is required.");

        try
        {
            var draft = await _maintenanceRepository.GetReceiptDraftByIdAsync(receiptDraftId, CurrentOrganizationId);
            if (draft == null)
                return NotFound("The receipt draft could not be found. Please refresh the page and try again.");

            if (draft.IsPromoted)
                return BadRequest("This draft has already been made into a receipt and cannot be changed.");

            var receipt = await _maintenanceRepository.GetReceiptByIdAsync(receiptId, CurrentOrganizationId);
            if (receipt == null)
                return NotFound("The receipt could not be found. Please refresh the page and try again.");

            if (receipt.OrganizationId != CurrentOrganizationId)
                return Unauthorized("You do not have access to this organization. Please contact your administrator.");

            var promotedDraft = await _maintenanceRepository.MarkReceiptDraftPromotedAsync(
                receiptDraftId,
                CurrentOrganizationId,
                receiptId,
                CurrentUser);

            var response = new ReceiptDraftResponseDto(promotedDraft);
            response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                promotedDraft.OrganizationId,
                null,
                promotedDraft.ReceiptPath,
                ImageType.Receipts);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error linking receipt draft {ReceiptDraftId} to receipt {ReceiptId}", receiptDraftId, receiptId);
            return ServerError("The receipt draft could not be linked.");
        }
    }

    [HttpPost("receipt-draft/{receiptDraftId:guid}/promote")]
    public async Task<IActionResult> PromoteReceiptDraft(Guid receiptDraftId)
    {
        if (receiptDraftId == Guid.Empty)
            return BadRequest("Receipt draft is required.");

        try
        {
            var draft = await _maintenanceRepository.GetReceiptDraftByIdAsync(receiptDraftId, CurrentOrganizationId);
            if (draft == null)
                return NotFound("The receipt draft could not be found. Please refresh the page and try again.");

            if (draft.IsPromoted)
                return BadRequest("This draft has already been made into a receipt and cannot be changed.");

            var (isValid, errorMessage, receiptDto) = ReceiptDraftPromotionMapper.ToCreateReceiptDto(draft);
            if (!isValid || receiptDto == null)
                return BadRequest(errorMessage ?? "This draft is not ready to be made into a receipt.");

            var periodCheck = await RefuseIfAccountingPeriodClosedAsync(
                _accountingRepository,
                CurrentOrganizationId,
                receiptDto.OfficeId,
                receiptDto.AccountingPeriod,
                "promote the receipt draft");
            if (periodCheck != null)
                return periodCheck;

            var receiptCode = await _organizationManager.GenerateEntityCodeAsync(receiptDto.OrganizationId, EntityType.Receipt);
            if (string.IsNullOrWhiteSpace(receiptCode))
                return ServerError("The receipt number could not be created.");

            var receipt = receiptDto.ToModel(receiptCode, CurrentUser);
            if (!string.IsNullOrWhiteSpace(draft.ReceiptPath))
            {
                var draftOffice = draft.OfficeId is > 0
                    ? await _organizationRepository.GetOfficeByIdAsync(draft.OfficeId.Value, draft.OrganizationId)
                    : null;
                var moved = await _fileService.RelocateStoredImageAsync(draft.ReceiptPath, draft.OrganizationId, draftOffice?.Name, "receipts", receiptCode, 2048);
                receipt.ReceiptPath = moved.Missing ? draft.ReceiptPath : moved.NewPath ?? draft.ReceiptPath;
            }

            var createdReceipt = await _accountingManager.CreateReceiptAsync(receipt, CurrentUser);
            await _maintenanceRepository.DeleteReceiptDraftByIdAsync(
                receiptDraftId,
                CurrentOrganizationId,
                CurrentUser);

            var response = new PromoteReceiptDraftResponseDto
            {
                Receipt = new ReceiptResponseDto(createdReceipt)
            };
            response.Receipt.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                createdReceipt.OrganizationId,
                null,
                createdReceipt.ReceiptPath,
                ImageType.Receipts);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error promoting receipt draft: {ReceiptDraftId}", receiptDraftId);
            return ServerError("The receipt draft could not be made into a receipt.");
        }
    }
    #endregion

    #region Put
    [HttpPut("receipt-draft")]
    public async Task<IActionResult> UpdateReceiptDraft([FromBody] UpdateReceiptDraftDto dto)
    {
        if (dto == null)
            return BadRequest("Receipt draft information is required.");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("You do not have access to this organization. Please contact your administrator.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var existing = await _maintenanceRepository.GetReceiptDraftByIdAsync(dto.ReceiptDraftId, CurrentOrganizationId);
            if (existing == null)
                return NotFound("The receipt draft could not be found. Please refresh the page and try again.");

            if (existing.IsPromoted)
                return BadRequest("This draft has already been made into a receipt and cannot be changed.");

            var draft = dto.ToModel(CurrentUser);
            draft.DraftCode = existing.DraftCode;
            var draftOfficeName = existing.OfficeId is > 0
                ? (await _organizationRepository.GetOfficeByIdAsync(existing.OfficeId.Value, existing.OrganizationId))?.Name
                : null;
            draft.ReceiptPath = await _fileAttachmentHelper.ResolveImagePathForUpdateAsync(
                existing.OrganizationId,
                draftOfficeName,
                dto.FileDetails,
                ImageType.Receipts,
                existing.ReceiptPath,
                dto.ReceiptPath,
                existing.DraftCode);

            var updated = await _maintenanceRepository.UpdateReceiptDraftAsync(draft);
            await _creditReportService.OverwriteMatchedVendorNameAsync(updated.OrganizationId, existing.VendorName, updated.VendorName, updated.VendorId);
            var response = new ReceiptDraftResponseDto(updated);
            response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(updated.OrganizationId, null, updated.ReceiptPath, ImageType.Receipts);
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating receipt draft: {ReceiptDraftId}", dto.ReceiptDraftId);
            return ServerError("The receipt draft could not be saved.");
        }
    }
    #endregion

    #region Delete
    [HttpDelete("receipt-draft/{receiptDraftId:guid}")]
    public async Task<IActionResult> DeleteReceiptDraftById(Guid receiptDraftId)
    {
        if (receiptDraftId == Guid.Empty)
            return BadRequest("Receipt draft is required.");

        try
        {
            var draft = await _maintenanceRepository.GetReceiptDraftByIdAsync(receiptDraftId, CurrentOrganizationId);
            if (draft == null)
                return NotFound("The receipt draft could not be found. Please refresh the page and try again.");

            if (draft.IsPromoted)
                return BadRequest("This draft has already been made into a receipt and cannot be deleted.");

            await _maintenanceRepository.DeleteReceiptDraftByIdAsync(receiptDraftId, CurrentOrganizationId, CurrentUser);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting receipt draft: {ReceiptDraftId}", receiptDraftId);
            return ServerError("The receipt draft could not be deleted.");
        }
    }
    #endregion
}
