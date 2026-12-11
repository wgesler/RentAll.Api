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
    public async Task<IActionResult> CreateDocsSession([FromBody] DocsSessionRequestDto? dto)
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
                var useLocalPreview = previewBaseUrl.Length > 0 && await IsLocalDocsPreviewRunningAsync(previewBaseUrl);
                return Ok(new { url = (useLocalPreview ? previewBaseUrl : DocsSite.DeployedDocsBaseUrl) + DocsSite.GuideUrlForTopic(dto?.Topic) });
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

    // The local preview (preview-docs.ps1) only runs while it is started; without it, the deployed docs open instead.
    private async Task<bool> IsLocalDocsPreviewRunningAsync(string previewBaseUrl)
    {
        try
        {
            using var client = HttpContext.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient();
            client.Timeout = TimeSpan.FromSeconds(1);
            using var response = await client.GetAsync(previewBaseUrl + DocsSite.BasePath + "/");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogInformation("Local docs preview not running at {PreviewBaseUrl}: {Message}", previewBaseUrl, ex.Message);
            return false;
        }
    }

    #endregion
}
