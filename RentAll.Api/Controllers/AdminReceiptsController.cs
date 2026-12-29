using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Admin;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;

namespace RentAll.Api.Controllers;

[ApiController]
[Route("api/admin/receipts")]
[Authorize]
public class AdminReceiptsController : BaseController
{
    private readonly IMaintenanceRepository _maintenanceRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IFileService _fileService;
    private readonly IMaintenanceManager _maintenanceManager;

    public AdminReceiptsController(
        IMaintenanceRepository maintenanceRepository,
        IOrganizationRepository organizationRepository,
        IFileService fileService,
        IMaintenanceManager maintenanceManager)
    {
        _maintenanceRepository = maintenanceRepository;
        _organizationRepository = organizationRepository;
        _fileService = fileService;
        _maintenanceManager = maintenanceManager;
    }

    [HttpGet("unmatched")]
    public async Task<IActionResult> GetUnmatched([FromQuery] Guid? organizationId, [FromQuery] int? officeId, [FromQuery] DateOnly? start, [FromQuery] DateOnly? end)
    {
        if (!IsSuperAdmin())
            return Unauthorized("You are not authorized to match receipts. Please contact your administrator.");

        var (organization, offices) = await ResolveOfficesAsync(organizationId, officeId);
        if (offices.Count == 0)
            return Ok(new UnmatchedReceiptsResponse());

        var officeIds = string.Join(",", offices.Select(office => office.OfficeId));
        var receipts = await _maintenanceRepository.GetReceiptsByCriteriaAsync(new ReceiptGetCriteria
        {
            OrganizationId = organization,
            OfficeIds = officeIds,
            IsActive = true,
            StartDate = start,
            EndDate = end
        });
        var missing = receipts
            .OrderByDescending(receipt => receipt.ReceiptDate)
            .ThenBy(receipt => receipt.ReceiptCode)
            .Select(receipt => new MissingReceiptDto
            {
                ReceiptId = receipt.ReceiptId,
                OfficeId = receipt.OfficeId,
                OfficeName = receipt.OfficeName,
                ReceiptCode = receipt.ReceiptCode,
                ReceiptDate = receipt.ReceiptDate,
                Amount = receipt.Amount,
                VendorName = receipt.VendorName,
                Description = receipt.Description,
                ReceiptPath = receipt.ReceiptPath
            })
            .ToList();

        return Ok(new UnmatchedReceiptsResponse { Receipts = missing });
    }

    [HttpGet("files")]
    public async Task<IActionResult> GetFiles([FromQuery] Guid? organizationId, [FromQuery] int? officeId)
    {
        if (!IsSuperAdmin())
            return Unauthorized("You are not authorized to match receipts. Please contact your administrator.");

        var (organization, offices) = await ResolveOfficesAsync(organizationId, officeId);
        var images = new List<UnassignedReceiptImageDto>();
        foreach (var office in offices)
        {
            var urls = await _fileService.ListRootImagesAsync(organization, office.Name, "receipts", null, null);
            foreach (var url in urls)
            {
                var fileName = url.TrimEnd('/').Split('/').LastOrDefault() ?? string.Empty;
                images.Add(new UnassignedReceiptImageDto
                {
                    Path = url,
                    FileName = fileName,
                    ContentType = ContentTypeFromName(fileName)
                });
            }
        }

        return Ok(images);
    }

    private async Task<(Guid OrganizationId, List<Office> Offices)> ResolveOfficesAsync(Guid? organizationId, int? officeId)
    {
        var organization = IsSuperAdmin() && organizationId.HasValue && organizationId.Value != Guid.Empty
            ? organizationId.Value
            : CurrentOrganizationId;
        var offices = (await _organizationRepository.GetOfficesByOrganizationIdAsync(organization)).ToList();
        if (officeId.HasValue)
            offices = offices.Where(office => office.OfficeId == officeId.Value).ToList();
        return (organization, offices);
    }

    [HttpGet("image")]
    public async Task<IActionResult> GetImage([FromQuery] Guid organizationId, [FromQuery] string path)
    {
        if (!IsSuperAdmin())
            return Unauthorized("You are not authorized to match receipts. Please contact your administrator.");
        if (string.IsNullOrWhiteSpace(path))
            return BadRequest("File path is required.");

        var organization = organizationId != Guid.Empty ? organizationId : CurrentOrganizationId;
        var details = await _fileService.GetImageDetailsAsync(organization, null, path, ImageType.Receipts);
        if (details == null || string.IsNullOrWhiteSpace(details.DataUrl))
            return NotFound("The file could not be found. Please refresh the page and try again.");

        return Ok(new { fileName = details.FileName, contentType = details.ContentType, dataUrl = details.DataUrl });
    }

    private static string ContentTypeFromName(string fileName)
    {
        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".pdf" => "application/pdf",
            _ => "application/octet-stream"
        };
    }

    [HttpPost("match")]
    public async Task<IActionResult> Match([FromBody] MatchReceiptFileDto dto)
    {
        if (!IsSuperAdmin())
            return Unauthorized("You are not authorized to match receipts. Please contact your administrator.");
        if (dto == null)
            return BadRequest("Receipt and file are required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Receipt and file are required.");

        var organization = dto.OrganizationId != Guid.Empty ? dto.OrganizationId : CurrentOrganizationId;
        var (status, receiptPath) = await _maintenanceManager.MatchReceiptFileAsync(organization, dto.ReceiptId, dto.SourcePath);
        return status switch
        {
            ReceiptFileMatchStatus.ReceiptNotFound => NotFound("The receipt could not be found. Please refresh the page and try again."),
            ReceiptFileMatchStatus.FileNotFound => BadRequest("The file could not be found. Please refresh the page and try again."),
            ReceiptFileMatchStatus.PathNotSaved => StatusCode(StatusCodes.Status500InternalServerError, "The receipt path was not saved."),
            _ => Ok(new { receiptPath })
        };
    }
}
