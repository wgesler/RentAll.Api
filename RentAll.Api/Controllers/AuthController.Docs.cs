using Microsoft.AspNetCore.DataProtection;
using RentAll.Api.Dtos.Auth;
using RentAll.Api.Services;

namespace RentAll.Api.Controllers;

public partial class AuthController
{
    #region Docs

    /// <summary>
    /// For the app's logo: returns a User Guide address that signs the current user straight in to the docs
    /// (a pass valid for two minutes), so they don't log in again.
    /// </summary>
    [HttpPost("docs-session")]
    public IActionResult CreateDocsSession([FromBody] DocsSessionRequestDto? dto)
    {
        var userId = CurrentUser;
        if (userId == Guid.Empty)
            return Unauthorized("User not authenticated");

        try
        {
            // Running without the docs built in (locally): open the local preview (preview-docs.ps1, every page, no login)
            // when DocsSettings:LocalPreviewBaseUrl is set, otherwise the deployed docs, which ask for a login there.
            if (!DocsSite.IsBuilt)
            {
                var previewBaseUrl = (_configuration["DocsSettings:LocalPreviewBaseUrl"] ?? string.Empty).Trim().TrimEnd('/');
                return Ok(new { url = (previewBaseUrl.Length > 0 ? previewBaseUrl : DocsSite.DeployedDocsBaseUrl) + DocsSite.GuideUrlForTopic(dto?.Topic) });
            }

            var baseUrl = (_appSettings.PublicApiBaseUrl ?? string.Empty).Trim().TrimEnd('/');
            if (string.IsNullOrWhiteSpace(baseUrl))
                baseUrl = $"{Request.Scheme}://{Request.Host}";

            var code = DocsSite.CreateSsoCode(HttpContext.RequestServices.GetRequiredService<IDataProtectionProvider>(), userId);
            var returnUrl = DocsSite.GuideUrlForTopic(dto?.Topic);
            var url = $"{baseUrl}{DocsSite.BasePath}/sso?code={Uri.EscapeDataString(code)}&returnUrl={Uri.EscapeDataString(returnUrl)}";
            return Ok(new { url });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating docs session");
            return StatusCode(500, new { message = "An error occurred while opening the User Guide" });
        }
    }

    #endregion
}
