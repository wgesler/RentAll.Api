using RentAll.Api.Dtos.Maintenances.Receipts;
using RentAll.Api.Services;
using RentAll.Infrastructure.Services;

namespace RentAll.Api.Controllers;

public partial class MaintenanceController
{
    #region Get
    [HttpPost("receipt/search")]
    public async Task<IActionResult> SearchReceipts([FromBody] GetReceiptsDto dto)
    {
        if (dto == null)
            return BadRequest("Receipt search criteria is required");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            var organizationId = IsSuperAdmin() && dto.OrganizationId.HasValue && dto.OrganizationId.Value != Guid.Empty
                ? dto.OrganizationId.Value
                : CurrentOrganizationId;
            var criteria = dto.ToCriteria(organizationId);
            var records = await _maintenanceRepository.GetReceiptsByCriteriaAsync(criteria);
            var response = records.Select(o => new ReceiptResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching receipts");
            return ServerError("An error occurred while retrieving receipts");
        }
    }

    [HttpGet("receipt")]
    public async Task<IActionResult> GetAllReceipts()
    {
        try
        {
            var records = await _maintenanceRepository.GetReceiptsByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
            var response = records.Select(o => new ReceiptResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting receipts");
            return ServerError("An error occurred while retrieving receipts");
        }
    }

    [HttpGet("receipt/office/{officeId:int}")]
    public async Task<IActionResult> GetReceiptsByOfficeId(int officeId)
    {
        if (officeId <= 0)
            return BadRequest("OfficeId is required");

        try
        {
            var officeAccess = officeId.ToString();
            var records = await _maintenanceRepository.GetReceiptsByOfficeIdsAsync(CurrentOrganizationId, officeAccess);
            var response = records.Select(o => new ReceiptResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting receipts");
            return ServerError("An error occurred while retrieving receipts");
        }
    }

    [HttpGet("receipt/property/{propertyId:guid}")]
    public async Task<IActionResult> GetReceiptsByPropertyId(Guid propertyId)
    {
        if (propertyId == Guid.Empty)
            return BadRequest("PropertyId is required");

        try
        {
            var records = await _maintenanceRepository.GetReceiptsByPropertyIdAsync(propertyId, CurrentOrganizationId, CurrentOfficeAccess);
            var response = records.Select(o => new ReceiptResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting receipts for property: {PropertyId}", propertyId);
            return ServerError("An error occurred while retrieving receipts");
        }
    }

    [HttpGet("receipt/{receiptId:guid}")]
    public async Task<IActionResult> GetReceiptById(Guid receiptId, [FromQuery] Guid? organizationId)
    {
        if (receiptId == Guid.Empty)
            return BadRequest("ReceiptId is required");

        try
        {
            var organization = IsSuperAdmin() && organizationId.HasValue && organizationId.Value != Guid.Empty
                ? organizationId.Value
                : CurrentOrganizationId;
            var record = await _maintenanceRepository.GetReceiptByIdAsync(receiptId, organization);
            if (record == null)
                return NotFound("Receipt record not found");

            var response = new ReceiptResponseDto(record);
            response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(record.OrganizationId, null, record.ReceiptPath, ImageType.Receipts);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting receipt by ID: {ReceiptId}", receiptId);
            return ServerError("An error occurred while retrieving the receipt");
        }
    }
    #endregion

    #region Post
    [HttpPost("receipt/extract")]
    public async Task<IActionResult> ExtractReceipt([FromBody] ExtractReceiptDto dto)
    {
        if (dto == null)
            return BadRequest("Receipt extract data is required");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("Invalid organization Id");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        if (!_documentIntelligenceService.IsEnabled)
            return BadRequest("Receipt document extraction is not configured.");

        try
        {
            if (ReceiptFileRules.IsWordDocument(dto.FileDetails!.FileName, dto.FileDetails.ContentType))
                return BadRequest(ReceiptFileRules.ConvertWordToPdfMessage);

            var fileBytes = ReceiptDocumentExtractionHelper.GetFileBytes(dto.FileDetails!);
            var contentType = string.IsNullOrWhiteSpace(dto.FileDetails!.ContentType)
                ? "application/octet-stream"
                : dto.FileDetails.ContentType;

            var extraction = await _documentIntelligenceService.ExtractReceiptAsync(fileBytes, contentType);
            var enrichment = await _receiptExtractEnrichmentService.EnrichAsync(
                extraction,
                dto.OrganizationId,
                dto.OfficeId);
            return Ok(ReceiptExtractResponseDto.FromExtraction(
                extraction,
                enrichment.BankCardId,
                enrichment.PropertyIds,
                enrichment.Warnings,
                enrichment.DetectedPropertyCodes,
                enrichment.CardPaymentDetected,
                enrichment.PropertyOfficeId));
        }
        catch (FormatException)
        {
            return BadRequest("Receipt file content is invalid.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting receipt document for organization {OrganizationId}", dto.OrganizationId);
            return ServerError("An error occurred while reading the receipt document");
        }
    }

    [HttpPost("receipt/credit-report")]
    public async Task<IActionResult> ProcessCreditReport([FromBody] CreditReportRequestDto dto)
    {
        if (dto == null)
            return BadRequest("Credit report data is required");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("Invalid organization Id");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            var response = await _creditReportService.ProcessAsync(dto, CurrentUser);
            return Ok(response);
        }
        catch (FormatException)
        {
            return BadRequest("Credit report file content is invalid.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing credit report for organization {OrganizationId}", dto.OrganizationId);
            return ServerError("An error occurred while reading the credit report");
        }
    }

    [HttpPost("receipt/credit-report/drafts")]
    public async Task<IActionResult> CreateCreditReportDrafts([FromBody] CreditReportCreateDraftsRequestDto dto)
    {
        if (dto == null)
            return BadRequest("Credit report draft data is required");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("Invalid organization Id");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            var response = await _creditReportService.CreateDraftsAsync(dto, CurrentUser);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating credit report drafts for organization {OrganizationId}", dto.OrganizationId);
            return ServerError("An error occurred while creating credit report drafts");
        }
    }

    [HttpPost("receipt/credit-report/matches")]
    public async Task<IActionResult> SaveCreditReportMatches([FromBody] CreditReportSaveMatchesRequestDto dto)
    {
        if (dto == null)
            return BadRequest("Credit report match data is required");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("Invalid organization Id");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            await _creditReportService.SaveMatchesAsync(dto);
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving credit report matches for organization {OrganizationId}", dto.OrganizationId);
            return ServerError("An error occurred while saving credit report matches");
        }
    }

    [HttpPost("receipt")]
    public async Task<IActionResult> CreateReceipt([FromBody] CreateReceiptDto dto)
    {
        if (dto == null)
            return BadRequest("Receipt data is required");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("Invalid organization Id");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        var periodCheck = await RefuseIfAccountingPeriodClosedAsync(_accountingRepository, CurrentOrganizationId, dto.OfficeId, dto.AccountingPeriod, "create the receipt");
        if (periodCheck != null)
            return periodCheck;

        try
        {
            var receiptCode = await _organizationManager.GenerateEntityCodeAsync(dto.OrganizationId, EntityType.Receipt);
            if (string.IsNullOrWhiteSpace(receiptCode))
                return ServerError("Unable to generate receipt code");

            var receipt = dto.ToModel(receiptCode, CurrentUser);
            var conversionResult = await ConvertReceiptToUsdAsync(receipt);
            if (conversionResult != null)
                return conversionResult;

            var office = await _organizationRepository.GetOfficeByIdAsync(dto.OfficeId, CurrentOrganizationId);
            receipt.ReceiptPath = await _fileAttachmentHelper.SaveImageIfPresentAsync(dto.OrganizationId, office?.Name, dto.FileDetails, ImageType.Receipts, receiptCode);

            var created = await _accountingManager.CreateReceiptAsync(receipt, CurrentUser);

            var response = new ReceiptResponseDto(created);
            response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(created.OrganizationId, office?.Name, created.ReceiptPath, ImageType.Receipts);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating receipt");
            return ServerError("An error occurred while creating the receipt");
        }
    }
    #endregion

    #region Put
    [HttpPut("receipt")]
    public async Task<IActionResult> UpdateReceipt([FromBody] UpdateReceiptDto dto)
    {
        if (dto == null)
            return BadRequest("Receipt data is required");

        if (!IsSuperAdmin() && dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("Invalid organization Id");

        var organization = IsSuperAdmin() && dto.OrganizationId != Guid.Empty
            ? dto.OrganizationId
            : CurrentOrganizationId;

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            var existing = await _maintenanceRepository.GetReceiptByIdAsync(dto.ReceiptId, organization);
            if (existing == null)
                return NotFound("Receipt record not found");

            var postingStatusCheck = RefuseIfDocumentUpdateNotAllowed(existing.PostingStatusId, "receipt");
            if (postingStatusCheck != null)
                return postingStatusCheck;

            var receipt = dto.ToModel(CurrentUser);
            receipt.PaymentTypeId = existing.PaymentTypeId;
            receipt.CheckPrinted = existing.CheckPrinted;
            var conversionResult = await RecalculateReceiptCurrencyAsync(receipt, existing, dto.RefreshExchangeRate, dto.CurrencyId);
            if (conversionResult != null)
                return conversionResult;
            var receiptOffice = await _organizationRepository.GetOfficeByIdAsync(existing.OfficeId, existing.OrganizationId);
            receipt.ReceiptPath = await _fileAttachmentHelper.ResolveImagePathForUpdateAsync(
                existing.OrganizationId, receiptOffice?.Name, dto.FileDetails, ImageType.Receipts, existing.ReceiptPath, dto.ReceiptPath, existing.ReceiptCode);

            Receipt updated;
            if (receipt.BankCardId == null)
                updated = await _accountingManager.UpdateBillAsync(receipt, CurrentUser);
            else
                updated = await _accountingManager.UpdateReceiptAsync(receipt, CurrentUser);

            await _creditReportService.OverwriteMatchedVendorNameAsync(updated.OrganizationId, existing.VendorName, updated.VendorName, updated.VendorId);
            var response = new ReceiptResponseDto(updated);
            response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(updated.OrganizationId, null, updated.ReceiptPath, ImageType.Receipts);
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating receipt: {ReceiptId}", dto.ReceiptId);
            return ServerError("An error occurred while updating the receipt");
        }
    }
    #endregion

    #region Delete
    [HttpDelete("receipt/{receiptId:guid}")]
    public async Task<IActionResult> DeleteReceiptByIdAsync(Guid receiptId)
    {
        if (receiptId == Guid.Empty)
            return BadRequest("ReceiptId is required");

        try
        {
            var receipt = await _maintenanceRepository.GetReceiptByIdAsync(receiptId, CurrentOrganizationId);
            if (receipt == null)
                return NotFound("Receipt record not found");

            var postingStatusCheck = RefuseIfDocumentDeleteNotAllowed(receipt.PostingStatusId, "receipt");
            if (postingStatusCheck != null)
                return postingStatusCheck;

            await _accountingManager.DeleteReceiptAsync(receiptId, CurrentOrganizationId, CurrentUser);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting receipt: {ReceiptId}", receiptId);
            return ServerError("An error occurred while deleting the receipt");
        }
    }

    #endregion
}
