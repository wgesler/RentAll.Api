using RentAll.Api.Dtos.Properties.PropertyPhotos;
using RentAll.Domain.Helpers;

namespace RentAll.Api.Controllers
{
    public partial class PropertyController
    {
        #region Get

        [HttpGet("photo/{photoId:int}")]
        public async Task<IActionResult> GetPropertyPhotoByIdAsync(int photoId)
        {
            if (photoId <= 0)
                return BadRequest("Photo is required.");

            try
            {
                var photo = await _propertyRepository.GetPropertyPhotoByIdAsync(photoId, CurrentOrganizationId);
                if (photo == null)
                    return NotFound("The photo could not be found. Please refresh the page and try again.");

                var property = await _propertyRepository.GetPropertyByIdAsync(photo.PropertyId, CurrentOrganizationId);
                var listingScope = ListingPhotoScope.Build(property?.OfficeName, property?.PropertyCode);

                var response = new PropertyPhotoResponseDto(photo);
                response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(CurrentOrganizationId, listingScope, photo.PhotoPath, ImageType.Photos);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting property photo by ID: {PhotoId}", photoId);
                return ServerError("The photos could not be loaded.");
            }
        }

        [HttpGet("{propertyId:guid}/photos")]
        public async Task<IActionResult> GetPropertyPhotosByPropertyIdAsync(Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property is required.");

            try
            {
                var property = await _propertyRepository.GetPropertyByIdAsync(propertyId, CurrentOrganizationId);
                if (property == null)
                    return NotFound("The property could not be found. Please refresh the page and try again.");

                var propertyCode = property.PropertyCode;
                var officeName = property.OfficeName;
                var photos = await _propertyRepository.GetPropertyPhotosByPropertyIdAsync(propertyId);

                var response = new List<PropertyPhotoResponseDto>();
                foreach (var photo in photos)
                {
                    var listingScope = ListingPhotoScope.Build(officeName, propertyCode);
                    var photoResponse = new PropertyPhotoResponseDto(photo);
                    photoResponse.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(CurrentOrganizationId, listingScope, photo.PhotoPath, ImageType.Photos);
                    response.Add(photoResponse);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting property photos by PropertyId: {PropertyId}", propertyId);
                return ServerError("The photos could not be loaded.");
            }
        }

        #endregion

        #region Post

        [HttpPost("{propertyId:guid}/photo")]
        public async Task<IActionResult> AddPropertyPhotoAsync(Guid propertyId, [FromBody] CreatePropertyPhotoDto dto)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property is required.");

            if (dto == null)
                return BadRequest("Photo information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var property = await _propertyRepository.GetPropertyByIdAsync(propertyId, CurrentOrganizationId);
                if (property == null)
                    return NotFound("The property could not be found. Please refresh the page and try again.");

                var listingScope = ListingPhotoScope.Build(property.OfficeName, property.PropertyCode);
                var photo = dto.ToModel(propertyId);
                photo.PhotoPath = await _fileAttachmentHelper.SaveImageIfPresentAsync(CurrentOrganizationId, listingScope, dto.FileDetails, ImageType.Photos) ?? string.Empty;

                var created = await _propertyRepository.CreatePropertyPhotoAsync(photo);
                var response = new PropertyPhotoResponseDto(created);
                response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(CurrentOrganizationId, listingScope, created.PhotoPath, ImageType.Photos);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding property photo: {PropertyId}", propertyId);
                return ServerError("The photo could not be uploaded.");
            }
        }

        #endregion

        #region Put

        [HttpPut("photo/order")]
        public async Task<IActionResult> UpdatePropertyPhotoOrderAsync([FromBody] UpdatePropertyPhotoOrderDto dto)
        {
            if (dto == null)
                return BadRequest("Photo update information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var existing = await _propertyRepository.GetPropertyPhotoByIdAsync(dto.PhotoId, CurrentOrganizationId);
                if (existing == null)
                    return NotFound("The photo could not be found. Please refresh the page and try again.");

                await _propertyRepository.UpdatePropertyPhotoOrderAsync(dto.PhotoId, dto.Order);
                existing.Order = dto.Order;

                return Ok(new PropertyPhotoResponseDto(existing));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating property photo order: {PhotoId}", dto.PhotoId);
                return ServerError("The photo order could not be saved.");
            }
        }

        /// <summary>Saves the order of all of a property's photos in one request (used when photos are dragged on the Listing tab).</summary>
        [HttpPut("photo/reorder")]
        public async Task<IActionResult> ReorderPropertyPhotosAsync([FromBody] ReorderPropertyPhotosDto dto)
        {
            if (dto == null)
                return BadRequest("Photo order information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var property = await _propertyRepository.GetPropertyByIdAsync(dto.PropertyId, CurrentOrganizationId);
                if (property == null)
                    return NotFound("The property could not be found. Please refresh the page and try again.");

                var photosById = (await _propertyRepository.GetPropertyPhotosByPropertyIdAsync(dto.PropertyId)).ToDictionary(photo => photo.PhotoId);
                if (dto.PhotoIds.Any(photoId => !photosById.ContainsKey(photoId)))
                    return BadRequest("One or more photos do not belong to this property.");

                for (var order = 0; order < dto.PhotoIds.Count; order++)
                {
                    var photo = photosById[dto.PhotoIds[order]];
                    if (photo.Order != order)
                        await _propertyRepository.UpdatePropertyPhotoOrderAsync(photo.PhotoId, order);
                }

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reordering property photos: {PropertyId}", dto.PropertyId);
                return ServerError("The photo order could not be saved.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("photo/{photoId:int}")]
        public async Task<IActionResult> DeletePropertyPhotoByIdAsync(int photoId)
        {
            if (photoId <= 0)
                return BadRequest("Photo is required.");

            try
            {
                var photo = await _propertyRepository.GetPropertyPhotoByIdAsync(photoId, CurrentOrganizationId);
                if (photo == null)
                    return NoContent();

                var property = await _propertyRepository.GetPropertyByIdAsync(photo.PropertyId, CurrentOrganizationId);
                var listingScope = ListingPhotoScope.Build(property?.OfficeName, property?.PropertyCode);

                if (!string.IsNullOrWhiteSpace(photo.PhotoPath))
                    await _fileService.DeleteImageAsync(CurrentOrganizationId, listingScope, photo.PhotoPath, ImageType.Photos);

                await _propertyRepository.DeletePropertyPhotoByIdAsync(photoId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting property photo: {PhotoId}", photoId);
                return ServerError("The photo could not be deleted.");
            }
        }

        #endregion

    }
}
