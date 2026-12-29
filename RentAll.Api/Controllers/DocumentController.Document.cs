using RentAll.Api.Dtos.Documents;

namespace RentAll.Api.Controllers
{
    public partial class DocumentController
    {

        #region Get
        [HttpPost("search")]
        public async Task<IActionResult> GetDocumentsAsync([FromBody] GetDocumentsDto dto)
        {
            if (dto == null)
                return BadRequest("Document search criteria is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var criteria = dto.ToCriteria(CurrentOrganizationId);
                var documents = await _documentRepository.GetDocumentsAsync(criteria);
                var response = new List<DocumentResponseDto>();
                foreach (var document in documents.Where(d => !d.IsDeleted))
                {
                    var documentDto = new DocumentResponseDto(document);
                    response.Add(documentDto);
                }
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting documents");
                return ServerError("The documents could not be loaded.");
            }
        }

        [HttpGet("{documentId}")]
        public async Task<IActionResult> GetDocumentByIdAsync(Guid documentId)
        {
            if (documentId == Guid.Empty)
                return BadRequest("Document is required.");

            try
            {
                var document = await _documentRepository.GetDocumentByIdAsync(documentId, CurrentOrganizationId);
                if (document == null || document.IsDeleted)
                    return NotFound("The document could not be found. Please refresh the page and try again.");

                var response = new DocumentResponseDto(document);
                response.FileDetails = await _fileAttachmentHelper.GetDocumentDetailsForResponseAsync(document.OrganizationId, document.OfficeName, document.DocumentPath);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting document by ID: {DocumentId}", documentId);
                return ServerError("The document could not be loaded.");
            }
        }
        #endregion

        #region Post
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateDocumentDto dto)
        {
            if (dto == null)
                return BadRequest("Document information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var model = dto.ToModel(CurrentOrganizationId, CurrentUser);

                model.DocumentPath = await _fileAttachmentHelper.SaveDocumentIfPresentAsync(CurrentOrganizationId, await GetOfficeNameAsync(dto.OfficeId), dto.FileDetails,
                    (DocumentType)dto.DocumentTypeId) ?? string.Empty;

                var created = await _documentRepository.CreateAsync(model);
                var response = new DocumentResponseDto(created);
                response.FileDetails = await _fileAttachmentHelper.GetDocumentDetailsForResponseAsync(created.OrganizationId, created.OfficeName, created.DocumentPath);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating document");
                return ServerError("The document could not be saved.");
            }
        }

        [HttpPost("upsert")]
        public async Task<IActionResult> UpsertByName([FromBody] UpsertDocumentDto dto)
        {
            if (dto == null)
                return BadRequest("Document information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var result = await _documentManager.UpsertByNameAsync(dto.ToModel(CurrentOrganizationId, CurrentUser), dto.FileDetails, CurrentUser);

                var response = new DocumentResponseDto(result);
                response.FileDetails = await _fileAttachmentHelper.GetDocumentDetailsForResponseAsync(result.OrganizationId, result.OfficeName, result.DocumentPath);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error upserting document by name: {FileName}", dto.FileName);
                return ServerError("The document could not be saved.");
            }
        }

        #endregion

        #region Put
        [HttpPut]
        public async Task<IActionResult> Update([FromBody] UpdateDocumentDto dto)
        {
            if (dto == null)
                return BadRequest("Document information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var existing = await _documentRepository.GetDocumentByIdAsync(dto.DocumentId, CurrentOrganizationId);
                if (existing == null || existing.IsDeleted)
                    return NotFound("The document could not be found. Please refresh the page and try again.");

                var model = dto.ToModel(CurrentUser);

                model.DocumentPath = await _fileAttachmentHelper.ResolveDocumentPathForUpdateAsync(existing.OrganizationId, existing.OfficeName,
                    dto.FileDetails, (DocumentType)dto.DocumentTypeId, existing.DocumentPath, null) ?? string.Empty;

                var updated = await _documentRepository.UpdateByIdAsync(model);
                var response = new DocumentResponseDto(updated);
                response.FileDetails = await _fileAttachmentHelper.GetDocumentDetailsForResponseAsync(updated.OrganizationId, existing.OfficeName, updated.DocumentPath);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating document: {DocumentId}", dto.DocumentId);
                return ServerError("The document could not be saved.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("{documentId}")]
        public async Task<IActionResult> DeleteDocumentByIdAsync(Guid documentId)
        {
            if (documentId == Guid.Empty)
                return BadRequest("Document is required.");

            try
            {
                await _documentManager.DeleteDocumentAsync(documentId, CurrentOrganizationId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting document: {DocumentId}", documentId);
                return ServerError("The document could not be deleted.");
            }
        }

        #endregion
    }
}
