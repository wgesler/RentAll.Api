using RentAll.Api.Dtos.Documents;
using RentAll.Domain.Interfaces.Services;

namespace RentAll.Api.Controllers
{
    public partial class DocumentController
    {
        [HttpPost("generate-download")]
        public async Task<IActionResult> GeneratePdfDownload([FromBody] GenerateDocumentFromHtmlDto dto)
        {
            if (dto == null)
                return BadRequest(new { message = "Document data is required" });

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(new { message = errorMessage ?? "Invalid request data" });

            try
            {
                // Generate PDF from HTML
                var pdfBytes = await _pdfGenerationService.ConvertHtmlToPdfAsync(dto.HtmlContent, new PdfOptions { Landscape = dto.Landscape });
                var fileName = dto.FileName ?? $"document-{Guid.NewGuid()}.pdf";

                // Return as file download
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating PDF for download");
                return StatusCode(500, new { message = "An error occurred while generating the PDF" });
            }
        }

        [HttpPost("generate")]
        public async Task<IActionResult> GenerateFromHtml([FromBody] GenerateDocumentFromHtmlDto dto)
        {
            if (dto == null)
                return BadRequest(new { message = "Document data is required" });

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(new { message = errorMessage ?? "Invalid request data" });

            try
            {
                var result = await _documentManager.GenerateFromHtmlAsync(CurrentOrganizationId, CurrentUser, dto.HtmlContent, dto.Landscape, dto.FileName, dto.OfficeId, dto.PropertyId, dto.ReservationId, dto.DocumentTypeId);

                var response = new DocumentResponseDto(result);
                response.FileDetails = await _fileAttachmentHelper.GetDocumentDetailsForResponseAsync(result.OrganizationId, result.OfficeName, result.DocumentPath);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating document from HTML");
                return StatusCode(500, new { message = "An error occurred while generating the document" });
            }
        }

    }
}
