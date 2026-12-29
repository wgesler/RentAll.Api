using RentAll.Api.Dtos.Properties.PropertyPhotos;
using RentAll.Domain.Helpers;

namespace RentAll.Api.Controllers
{
    public partial class CommonController
    {
        [HttpGet("property-listing/{token}")]
        public async Task<IActionResult> GetPublicPropertyListingByTokenAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return BadRequest("This link is not valid.");

            try
            {
                token = ShareToken.Normalize(token);
                if (string.IsNullOrWhiteSpace(token))
                    return BadRequest("This link is not valid.");

                var tokenHash = ShareToken.ComputeSha256Hex(token);
                var share = await _propertyRepository.GetPropertyListingShareByTokenHashAsync(tokenHash);
                if (share == null)
                    return NotFound("This listing could not be found.");

                var property = await _propertyRepository.GetPropertyByIdAsync(share.PropertyId, share.OrganizationId);
                if (property == null)
                    return NotFound("This listing could not be found.");

                var listingScope = ListingPhotoScope.Build(property.OfficeName, property.PropertyCode);
                var photoOrganizationId = property.OrganizationId != Guid.Empty
                    ? property.OrganizationId
                    : share.OrganizationId;
                var photos = await _propertyRepository.GetPropertyPhotosByPropertyIdAsync(share.PropertyId);
                var photoDtos = photos
                    .Select(async p =>
                    {
                        var dto = new PropertyPhotoResponseDto(p);
                        dto.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                            photoOrganizationId,
                            listingScope,
                            dto.PhotoPath,
                            ImageType.Photos);

                        var hasInlineBytes = dto.FileDetails != null
                            && (!string.IsNullOrWhiteSpace(dto.FileDetails.DataUrl)
                                || !string.IsNullOrWhiteSpace(dto.FileDetails.File));
                        if (hasInlineBytes)
                        {
                            // Public listing should render from bytes, not direct blob links.
                            dto.PhotoPath = string.Empty;
                            return dto;
                        }

                        if (!string.IsNullOrWhiteSpace(dto.PhotoPath))
                        {
                            var normalizedPath = dto.PhotoPath.Trim().Replace("\\", "/");
                            if (!Uri.TryCreate(normalizedPath, UriKind.Absolute, out _))
                            {
                                if (!normalizedPath.StartsWith("/"))
                                    normalizedPath = "/" + normalizedPath;

                                var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
                                normalizedPath = $"{baseUrl}{normalizedPath}";
                            }

                            dto.PhotoPath = normalizedPath;
                        }

                        return dto;
                    })
                    .ToList();
                var resolvedPhotoDtos = await Task.WhenAll(photoDtos);

                var response = new PublicPropertyListingResponseDto
                {
                    Property = new PropertyResponseDto(property),
                    Photos = resolvedPhotoDtos.ToList()
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public property listing by token");
                return ServerError("The property listing could not be loaded.");
            }
        }
    }
}
