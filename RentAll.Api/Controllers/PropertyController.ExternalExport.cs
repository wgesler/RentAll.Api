using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Properties.PropertyPhotos;
using RentAll.Domain.Models.Properties;

namespace RentAll.Api.Controllers;

public partial class PropertyController
{
    [AllowAnonymous]
    [HttpGet("external")]
    public async Task<IActionResult> GetExternalPropertiesAsync([FromQuery] ExternalPropertyExportQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.Validate();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        var accessError = await ValidateExternalPropertyAccessAsync(query.OrganizationId, query.OfficeId);
        if (accessError != null)
            return accessError;

        try
        {
            var exportProperties = (await _propertyRepository.GetExternalExportListByOrganizationIdAsync(query.OrganizationId))
                .Where(property => property.OfficeId == query.OfficeId)
                .ToList();

            var primaryPhotos = (await _propertyRepository.GetPrimaryPropertyPhotosByPropertyIdsAsync(
                exportProperties.Select(property => property.PropertyId).ToList()))
                .ToDictionary(photo => photo.PropertyId);

            var properties = new List<ExternalPropertyExportItemDto>();
            foreach (var exportProperty in exportProperties.OrderBy(property => property.PropertyCode))
            {
                var propertyDto = ExternalPropertyExportItemDto.FromExportList(exportProperty);
                propertyDto.ApplyAgreement(await _propertyRepository.GetPropertyAgreementByPropertyIdAsync(exportProperty.PropertyId));
                if (primaryPhotos.TryGetValue(exportProperty.PropertyId, out var primaryPhoto))
                {
                    propertyDto.PrimaryPhotoUrl = await ResolveExternalPrimaryPhotoUrlAsync(
                        exportProperty.OrganizationId,
                        exportProperty.OfficeName,
                        exportProperty.PropertyCode,
                        primaryPhoto);
                }

                properties.Add(propertyDto);
            }

            return Ok(new ExternalPropertyExportResponseDto
            {
                OrganizationId = query.OrganizationId,
                OfficeId = query.OfficeId,
                Properties = properties
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting external property export list. OrganizationId={OrganizationId}, OfficeId={OfficeId}",
                query.OrganizationId,
                query.OfficeId);
            return ServerError("An error occurred while retrieving properties");
        }
    }

    // .../code/{propertyCode}: lookup by RentAll's propertyCode.
    [AllowAnonymous]
    [HttpGet("code/{propertyCode}")]
    public async Task<IActionResult> GetExternalPropertyByCodeAsync(
        string propertyCode,
        [FromQuery] ExternalPropertyExportQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.Validate();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        if (string.IsNullOrWhiteSpace(propertyCode))
            return BadRequest("PropertyCode is required");

        var accessError = await ValidateExternalPropertyAccessAsync(query.OrganizationId, query.OfficeId);
        if (accessError != null)
            return accessError;

        try
        {
            var property = await ResolveExternalExportPropertyAsync(query.OrganizationId, propertyCode.Trim());
            if (property == null || property.OfficeId != query.OfficeId)
                return NotFound("Property not found");

            return Ok(await BuildExternalPropertyDetailAsync(query, property));
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting external property export detail. OrganizationId={OrganizationId}, OfficeId={OfficeId}, PropertyCode={PropertyCode}",
                query.OrganizationId,
                query.OfficeId,
                propertyCode);
            return ServerError("An error occurred while retrieving the property");
        }
    }

    // .../code/{propertyCode}/photos: lookup by RentAll's propertyCode.
    [AllowAnonymous]
    [HttpGet("code/{propertyCode}/photos")]
    public async Task<IActionResult> GetExternalPropertyPhotosAsync(
        string propertyCode,
        [FromQuery] ExternalPropertyOrganizationQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.Validate();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        if (string.IsNullOrWhiteSpace(propertyCode))
            return BadRequest("PropertyCode is required");

        var accessError = await ValidateExternalPropertyOrganizationAccessAsync(query.OrganizationId);
        if (accessError != null)
            return accessError;

        try
        {
            var property = await ResolveExternalExportPropertyAsync(query.OrganizationId, propertyCode.Trim());
            if (property == null)
                return NotFound("Property not found");

            return Ok(await BuildExternalPropertyPhotosAsync(property));
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting external property photos. OrganizationId={OrganizationId}, PropertyCode={PropertyCode}",
                query.OrganizationId,
                propertyCode);
            return ServerError("An error occurred while retrieving property photos");
        }
    }

    // GET returns only the requesting organization's own properties.
    private async Task<Property?> ResolveExternalExportPropertyAsync(Guid requestingOrganizationId, string propertyCode)
    {
        var organizationProperty = await _propertyRepository.GetPropertyByCodeAsync(propertyCode, requestingOrganizationId);
        return IsExternalExportEligible(organizationProperty) ? organizationProperty : null;
    }

    // .../external/{externalRefNo}: lookup by the client's externalRefNo only.
    [AllowAnonymous]
    [HttpGet("external/{externalRefNo}")]
    public async Task<IActionResult> GetExternalPropertyByExternalRefNoAsync(string externalRefNo, [FromQuery] ExternalPropertyExportQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.Validate();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        if (string.IsNullOrWhiteSpace(externalRefNo))
            return BadRequest("ExternalRefNo is required");

        var accessError = await ValidateExternalPropertyAccessAsync(query.OrganizationId, query.OfficeId);
        if (accessError != null)
            return accessError;

        try
        {
            var properties = await ResolveExternalExportPropertiesByExternalRefNoAsync(query.OrganizationId, externalRefNo.Trim());
            var property = properties.FirstOrDefault(item => item.OfficeId == query.OfficeId);
            if (property == null)
                return NotFound("Property not found");

            return Ok(await BuildExternalPropertyDetailAsync(query, property));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting external property by externalRefNo. OrganizationId={OrganizationId}, OfficeId={OfficeId}, ExternalRefNo={ExternalRefNo}", query.OrganizationId, query.OfficeId, externalRefNo);
            return ServerError("An error occurred while retrieving the property");
        }
    }

    // .../external/{externalRefNo}/photos: lookup by the client's externalRefNo only.
    [AllowAnonymous]
    [HttpGet("external/{externalRefNo}/photos")]
    public async Task<IActionResult> GetExternalPropertyPhotosByExternalRefNoAsync(string externalRefNo, [FromQuery] ExternalPropertyOrganizationQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.Validate();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        if (string.IsNullOrWhiteSpace(externalRefNo))
            return BadRequest("ExternalRefNo is required");

        var accessError = await ValidateExternalPropertyOrganizationAccessAsync(query.OrganizationId);
        if (accessError != null)
            return accessError;

        try
        {
            var properties = await ResolveExternalExportPropertiesByExternalRefNoAsync(query.OrganizationId, externalRefNo.Trim());
            if (properties.Count == 0)
                return NotFound("Property not found");
            if (properties.Count > 1)
                return BadRequest("ExternalRefNo matches more than one property; use code/{propertyCode}/photos.");

            return Ok(await BuildExternalPropertyPhotosAsync(properties[0]));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting external property photos by externalRefNo. OrganizationId={OrganizationId}, ExternalRefNo={ExternalRefNo}", query.OrganizationId, externalRefNo);
            return ServerError("An error occurred while retrieving property photos");
        }
    }

    private async Task<ExternalPropertyExportResponseDto> BuildExternalPropertyDetailAsync(ExternalPropertyExportQueryDto query, Property property)
    {
        var propertyDto = ExternalPropertyExportItemDto.FromProperty(property);
        if (property.OrganizationId == query.OrganizationId)
            propertyDto.ApplyAgreement(await _propertyRepository.GetPropertyAgreementByPropertyIdAsync(property.PropertyId));
        var primaryPhotos = await _propertyRepository.GetPrimaryPropertyPhotosByPropertyIdsAsync([property.PropertyId]);
        var primaryPhoto = primaryPhotos.FirstOrDefault();
        if (primaryPhoto != null)
        {
            propertyDto.PrimaryPhotoUrl = await ResolveExternalPrimaryPhotoUrlAsync(
                property.OrganizationId,
                property.OfficeName,
                property.PropertyCode,
                primaryPhoto);
        }

        return new ExternalPropertyExportResponseDto
        {
            OrganizationId = query.OrganizationId,
            OfficeId = query.OfficeId,
            Properties = [propertyDto]
        };
    }

    private async Task<ExternalPropertyPhotosExportResponseDto> BuildExternalPropertyPhotosAsync(Property property)
    {
        var photos = await _propertyRepository.GetPropertyPhotosByPropertyIdAsync(property.PropertyId);
        var photoItems = new List<ExternalPropertyPhotoUrlItemDto>();

        foreach (var photo in photos.OrderBy(item => item.Order).ThenBy(item => item.PhotoId))
        {
            var url = await ResolveExternalPrimaryPhotoUrlAsync(
                property.OrganizationId,
                property.OfficeName,
                property.PropertyCode,
                photo);
            if (string.IsNullOrWhiteSpace(url))
                continue;

            photoItems.Add(new ExternalPropertyPhotoUrlItemDto
            {
                Url = url,
                SortOrder = photo.Order
            });
        }

        return new ExternalPropertyPhotosExportResponseDto
        {
            PropertyCode = property.PropertyCode,
            Photos = photoItems
        };
    }

    // The organization's own eligible properties with this externalRefNo.
    private async Task<List<Property>> ResolveExternalExportPropertiesByExternalRefNoAsync(Guid organizationId, string externalRefNo)
    {
        var codes = (await _propertyRepository.GetExternalExportListByOrganizationIdAsync(organizationId))
            .Where(item => string.Equals(item.ExternalRefNo?.Trim(), externalRefNo, StringComparison.OrdinalIgnoreCase))
            .Select(item => item.PropertyCode)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var properties = new List<Property>();
        foreach (var code in codes)
        {
            var property = await ResolveExternalExportPropertyAsync(organizationId, code);
            if (property != null)
                properties.Add(property);
        }

        return properties;
    }

    private static bool IsExternalExportEligible(Property? property) =>
        property != null
        && property.IsActive
        && !property.OfflineChecked;

    private async Task<string?> ResolveExternalPrimaryPhotoUrlAsync(
        Guid organizationId,
        string? officeName,
        string propertyCode,
        PropertyPhoto primaryPhoto)
    {
        var listingScope = BuildListingPhotoScope(officeName, propertyCode);
        var fileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
            organizationId,
            listingScope,
            primaryPhoto.PhotoPath,
            ImageType.Photos);

        if (fileDetails != null && !string.IsNullOrWhiteSpace(fileDetails.DataUrl))
            return fileDetails.DataUrl;

        if (string.IsNullOrWhiteSpace(primaryPhoto.PhotoPath))
            return null;

        var normalizedPath = primaryPhoto.PhotoPath.Trim().Replace("\\", "/");
        if (Uri.TryCreate(normalizedPath, UriKind.Absolute, out var absoluteUri))
            return absoluteUri.ToString();

        if (!normalizedPath.StartsWith('/'))
            normalizedPath = "/" + normalizedPath;

        var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        return $"{baseUrl}{normalizedPath}";
    }
}
