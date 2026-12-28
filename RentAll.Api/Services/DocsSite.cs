using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.FileProviders;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RentAll.Api.Services;

/// <summary>
/// The User Guide and API reference at /docs. The User Guide is behind the RentAll login; the API reference and the docs home page are open to everyone.
/// The deploy builds the sites into the DocsSite folder; /docs/login checks a RentAll email and password and sets a docs-only cookie.
/// From the app, the logo signs straight in: the app asks api/auth/docs-session (with its login) for a short-lived pass, and /docs/sso turns it into the docs cookie.
/// Like the app's menus, each User Guide page is shown only to the roles and organization features its front matter allows
/// (guide-access.json, written by user-guide/build_access.py); hidden pages are blocked, left out of search and removed from the menu.
/// </summary>
public static class DocsSite
{
    public const string Scheme = "DocsCookie";
    public const string BasePath = "/docs";
    private static readonly TimeSpan LoginRateWindow = TimeSpan.FromMinutes(15);
    private const string GuidePrefix = "/guide/";
    private const string GroupsClaim = "docs_groups";
    private const string FeaturesClaim = "docs_features";
    private const string PartnerClaim = "docs_partner";
    private static readonly string SiteRoot = Path.Combine(AppContext.BaseDirectory, "DocsSite");
    private static readonly Lazy<Dictionary<string, List<GuidePageRule>>> GuideAccess = new(LoadGuideAccess);
    private const string SsoPurpose = "RentAll.Docs.Sso";
    /// <summary>Production docs address: used when DocsSettings:DeployedDocsBaseUrl is not set (production and local).</summary>
    public const string DefaultDeployedDocsBaseUrl = "https://api.rentallexchange.com";
    public static bool IsBuilt => Directory.Exists(SiteRoot);
    private static readonly TimeSpan SsoLifetime = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Where this environment's docs are deployed; an API without the docs built in (for example running locally) sends people there.
    /// Staging sets DocsSettings:DeployedDocsBaseUrl so it never falls back to production.
    /// </summary>
    public static string GetDeployedDocsBaseUrl(IConfiguration configuration)
    {
        var configured = (configuration["DocsSettings:DeployedDocsBaseUrl"] ?? string.Empty).Trim().TrimEnd('/');
        return configured.Length > 0 ? configured : DefaultDeployedDocsBaseUrl;
    }

    public static AuthenticationBuilder AddDocsSiteCookie(this AuthenticationBuilder builder)
    {
        return builder.AddCookie(Scheme, options =>
        {
            options.Cookie.Name = "rentall_docs";
            options.Cookie.Path = BasePath;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
        });
    }

    public static void UseDocsSite(this WebApplication app)
    {
        var siteRoot = SiteRoot;

        app.Map(BasePath, docs =>
        {
            docs.Map("/login", login => login.Run(HandleLoginAsync));
            docs.Map("/logout", logout => logout.Run(HandleLogoutAsync));
            docs.Map("/sso", sso => sso.Run(HandleSsoAsync));

            docs.Use(async (context, next) =>
            {
                if (!Directory.Exists(siteRoot))
                {
                    context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    await context.Response.WriteAsync("The documentation is not built into this deployment.");
                    return;
                }

                var path = context.Request.Path.Value ?? string.Empty;
                if (!IsPublicPath(path))
                {
                    var result = await context.AuthenticateAsync(Scheme);
                    if (!result.Succeeded)
                    {
                        var returnUrl = BasePath + path + context.Request.QueryString;
                        context.Response.Redirect($"{BasePath}/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
                        return;
                    }

                    var access = DocsUserAccess.FromPrincipal(result.Principal!);
                    if (path.Equals("/guide-hidden.json", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Response.Headers.CacheControl = "private, no-cache";
                        await context.Response.WriteAsJsonAsync(GetHiddenGuidePages(access));
                        return;
                    }

                    if (path.StartsWith(GuidePrefix, StringComparison.OrdinalIgnoreCase) && !await AuthorizeGuideRequestAsync(context, path, access))
                        return;
                }

                // Folders need a trailing slash so the pages' relative links work.
                if (path.Length == 0 || (!Path.HasExtension(path) && !path.EndsWith('/') && Directory.Exists(Path.Combine(siteRoot, path.TrimStart('/')))))
                {
                    context.Response.Redirect(BasePath + path + "/" + context.Request.QueryString);
                    return;
                }

                context.Response.Headers.CacheControl = "private, no-cache";
                await next();
            });

            if (Directory.Exists(siteRoot))
            {
                var files = new PhysicalFileProvider(siteRoot);
                docs.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
                docs.UseStaticFiles(new StaticFileOptions { FileProvider = files });
            }

            // A User Guide page that doesn't exist opens the guide's Welcome page instead of "not found".
            docs.Run(context =>
            {
                var path = context.Request.Path.Value ?? string.Empty;
                if (path.StartsWith(GuidePrefix, StringComparison.OrdinalIgnoreCase) && !Path.HasExtension(path))
                    context.Response.Redirect($"{BasePath}/guide/welcome/");
                else
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            });
        });
    }

    #region User Guide Access
    private sealed class GuidePageRule
    {
        public List<string>? Roles { get; set; }
        public List<string>? Features { get; set; }
        public List<string>? FeatureExemptRoles { get; set; }
        public bool HideForPartner { get; set; }
    }

    private sealed class DocsUserAccess
    {
        public HashSet<string> Groups { get; init; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> Features { get; init; } = new(StringComparer.OrdinalIgnoreCase);
        public bool IsPartner { get; init; }
        public bool IsSuperAdmin => Groups.Contains("SuperAdmin");
        // The full PDF holds every page, so only users who can see every page can download it.
        public bool CanDownloadGuidePdf => IsSuperAdmin || Groups.Contains("Admin");

        public static DocsUserAccess FromPrincipal(ClaimsPrincipal principal)
        {
            return new DocsUserAccess
            {
                Groups = SplitClaim(principal.FindFirst(GroupsClaim)?.Value),
                Features = SplitClaim(principal.FindFirst(FeaturesClaim)?.Value),
                IsPartner = principal.FindFirst(PartnerClaim)?.Value == "true"
            };
        }

        private static HashSet<string> SplitClaim(string? value)
        {
            return new HashSet<string>((value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.OrdinalIgnoreCase);
        }
    }

    private static Dictionary<string, List<GuidePageRule>> LoadGuideAccess()
    {
        var accessFile = Path.Combine(SiteRoot, "guide-access.json");
        if (!File.Exists(accessFile))
            return new Dictionary<string, List<GuidePageRule>>(StringComparer.OrdinalIgnoreCase);

        using var stream = File.OpenRead(accessFile);
        using var document = JsonDocument.Parse(stream);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var pages = new Dictionary<string, List<GuidePageRule>>(StringComparer.OrdinalIgnoreCase);
        foreach (var page in document.RootElement.GetProperty("pages").EnumerateObject())
            pages[page.Name] = page.Value.Deserialize<List<GuidePageRule>>(options) ?? [];
        return pages;
    }

    private static bool CanViewGuidePage(string pageKey, DocsUserAccess access)
    {
        if (access.IsSuperAdmin || !GuideAccess.Value.TryGetValue(pageKey, out var rules))
            return true;

        foreach (var rule in rules)
        {
            if (rule.Roles is { Count: > 0 } && !rule.Roles.Any(access.Groups.Contains))
                return false;
            var featureExempt = rule.FeatureExemptRoles?.Any(access.Groups.Contains) ?? false;
            if (rule.Features is { Count: > 0 } && !featureExempt && !rule.Features.All(access.Features.Contains))
                return false;
            if (rule.HideForPartner && access.IsPartner)
                return false;
        }

        return true;
    }

    // Page paths relative to /docs/guide/ (for example "accounting/bank/deposits/") that this user cannot see.
    private static List<string> GetHiddenGuidePages(DocsUserAccess access)
    {
        var hidden = GuideAccess.Value.Keys.Where(pageKey => !CanViewGuidePage(pageKey, access)).ToList();
        if (!access.CanDownloadGuidePdf)
            hidden.Add("pdf/");
        return hidden;
    }

    private static async Task<bool> AuthorizeGuideRequestAsync(HttpContext context, string path, DocsUserAccess access)
    {
        var relative = path[GuidePrefix.Length..];

        if (relative.StartsWith("pdf/", StringComparison.OrdinalIgnoreCase) && !access.CanDownloadGuidePdf)
        {
            await WriteNotAvailableAsync(context, "The full User Guide PDF is available to administrators.");
            return false;
        }

        if (relative.Equals("search/search_index.json", StringComparison.OrdinalIgnoreCase))
        {
            await WriteFilteredSearchIndexAsync(context, access);
            return false;
        }

        var pageKey = relative.EndsWith("index.html", StringComparison.OrdinalIgnoreCase) ? relative[..^"index.html".Length] : relative;
        if (pageKey.Length > 0 && !pageKey.EndsWith('/'))
            pageKey += "/";

        if (!CanViewGuidePage(pageKey, access))
        {
            await WriteNotAvailableAsync(context, "This page isn't available for your role or your organization's features.");
            return false;
        }

        return true;
    }

    // Search only finds pages this user can see.
    private static async Task WriteFilteredSearchIndexAsync(HttpContext context, DocsUserAccess access)
    {
        var indexFile = Path.Combine(SiteRoot, "guide", "search", "search_index.json");
        if (!File.Exists(indexFile))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var index = JsonNode.Parse(await File.ReadAllTextAsync(indexFile))!;
        if (index["docs"] is JsonArray docs)
        {
            foreach (var doc in docs.ToList())
            {
                var location = doc?["location"]?.GetValue<string>() ?? string.Empty;
                var pageKey = location.Split('#')[0];
                if (pageKey.Length > 0 && !CanViewGuidePage(pageKey, access))
                    docs.Remove(doc);
            }
        }

        context.Response.ContentType = "application/json";
        context.Response.Headers.CacheControl = "private, no-cache";
        await context.Response.WriteAsync(index.ToJsonString());
    }

    private static async Task WriteNotAvailableAsync(HttpContext context, string message)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync(
            "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>Not available - RentAll User Guide</title>" +
            "<style>body{font-family:'Segoe UI',Roboto,Arial,sans-serif;background:#F5F7FA;display:flex;align-items:center;justify-content:center;min-height:100vh;margin:0}" +
            "main{background:#fff;border-top:6px solid #3F51B5;border-radius:14px;box-shadow:0 10px 30px rgba(0,0,0,.1);padding:28px;max-width:420px;text-align:center}" +
            "h1{color:#3F51B5;font-size:1.3rem;margin:0 0 8px}a{color:#3F51B5}</style></head><body><main>" +
            $"<h1>Not available</h1><p>{System.Net.WebUtility.HtmlEncode(message)}</p><p><a href=\"{BasePath}/guide/welcome/\">Go to the User Guide</a></p></main></body></html>");
    }
    #endregion

    // Open to everyone: the docs home page, the API reference (for integration partners), and the logo and icon the login page shows.
    private static bool IsPublicPath(string path)
    {
        return path.Length == 0
            || path == "/"
            || path.Equals("/index.html", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/api", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/images/", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task HandleLoginAsync(HttpContext context)
    {
        var siteRoot = SiteRoot;
        var returnUrl = SafeReturnUrl(context.Request.Query["returnUrl"].ToString());

        if (HttpMethods.IsGet(context.Request.Method))
        {
            var loginPage = Path.Combine(siteRoot, "login.html");
            if (!File.Exists(loginPage))
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                await context.Response.WriteAsync("The documentation is not built into this deployment.");
                return;
            }

            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers.CacheControl = "no-store";
            await context.Response.SendFileAsync(loginPage);
            return;
        }

        if (!HttpMethods.IsPost(context.Request.Method) || !context.Request.HasFormContentType)
        {
            context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
            return;
        }

        var form = await context.Request.ReadFormAsync();
        returnUrl = SafeReturnUrl(form["returnUrl"].ToString());
        var email = form["email"].ToString().Trim();
        var password = form["password"].ToString();
        var failedUrl = $"{BasePath}/login?error=1&returnUrl={Uri.EscapeDataString(returnUrl)}";

        var forwardedFor = context.Request.Headers["X-Forwarded-For"].ToString();
        var clientIp = string.IsNullOrWhiteSpace(forwardedFor) ? context.Connection.RemoteIpAddress?.ToString() ?? "unknown" : forwardedFor.Split(',')[0].Trim();
        if (!RequestRateLimiter.TryRecord("docs-login", clientIp, 10, LoginRateWindow))
        {
            context.Response.Redirect($"{BasePath}/login?error=2&returnUrl={Uri.EscapeDataString(returnUrl)}");
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            context.Response.Redirect(failedUrl);
            return;
        }

        var userRepository = context.RequestServices.GetRequiredService<IUserRepository>();
        var authManager = context.RequestServices.GetRequiredService<IAuthManager>();
        var user = await userRepository.GetUserByEmailAsync(email);
        if (user == null || !user.IsActive || !await authManager.VerifyPasswordAsync(user.UserId, password))
        {
            context.Response.Redirect(failedUrl);
            return;
        }

        await SignInUserAsync(context, user);
        context.Response.Redirect(returnUrl);
    }

    #region Sign In From The App
    /// <summary>A pass for /docs/sso, valid for two minutes, for a user already signed in to the app.</summary>
    public static string CreateSsoCode(IDataProtectionProvider dataProtectionProvider, Guid userId)
    {
        return dataProtectionProvider.CreateProtector(SsoPurpose).ToTimeLimitedDataProtector()
            .Protect(userId.ToString(), DateTimeOffset.UtcNow.Add(SsoLifetime));
    }

    /// <summary>The User Guide address for a topic (for example "welcome" or "accounting/bank/deposits").</summary>
    public static string GuideUrlForTopic(string? topic)
    {
        var clean = new string((topic ?? string.Empty).Where(c => char.IsLetterOrDigit(c) || c == '/' || c == '-').ToArray()).Trim('/');
        if (clean.Length == 0 || clean.Contains("//"))
            clean = "welcome";
        return $"{BasePath}/guide/{clean}/";
    }

    private static async Task HandleSsoAsync(HttpContext context)
    {
        var returnUrl = SafeReturnUrl(context.Request.Query["returnUrl"].ToString());
        var loginUrl = $"{BasePath}/login?returnUrl={Uri.EscapeDataString(returnUrl)}";
        var code = context.Request.Query["code"].ToString();

        Guid userId;
        try
        {
            var protector = context.RequestServices.GetRequiredService<IDataProtectionProvider>().CreateProtector(SsoPurpose).ToTimeLimitedDataProtector();
            if (string.IsNullOrWhiteSpace(code) || !Guid.TryParse(protector.Unprotect(code), out userId))
            {
                context.Response.Redirect(loginUrl);
                return;
            }
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            // Expired or not issued by this API: sign in with the docs login instead.
            context.Response.Redirect(loginUrl);
            return;
        }

        var user = await context.RequestServices.GetRequiredService<IUserRepository>().GetUserByIdAsync(userId);
        if (user == null || !user.IsActive)
        {
            context.Response.Redirect(loginUrl);
            return;
        }

        await SignInUserAsync(context, user);
        context.Response.Redirect(returnUrl);
    }
    #endregion

    private static async Task SignInUserAsync(HttpContext context, User user)
    {
        // What the user can see in the User Guide: their roles, their organization's features and whether it is a Partner organization.
        var organizationRepository = context.RequestServices.GetRequiredService<IOrganizationRepository>();
        var organization = await organizationRepository.GetOrganizationByIdAsync(user.OrganizationId);
        var features = (await organizationRepository.GetFeaturesByOrganizationIdAsync(user.OrganizationId))
            .Where(feature => feature.HasAccess)
            .Select(feature => feature.FeatureTypeId.ToString());
        var groups = user.UserGroups ?? [];
        var isPartner = groups.Contains("PartnerAdmin", StringComparer.OrdinalIgnoreCase) || organization?.OrganizationType == OrganizationType.Partner;

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}".Trim()),
            new Claim(GroupsClaim, string.Join(",", groups)),
            new Claim(FeaturesClaim, string.Join(",", features)),
            new Claim(PartnerClaim, isPartner ? "true" : "false")
        ], Scheme);
        await context.SignInAsync(Scheme, new ClaimsPrincipal(identity));
    }

    private static async Task HandleLogoutAsync(HttpContext context)
    {
        await context.SignOutAsync(Scheme);
        context.Response.Redirect($"{BasePath}/login?signedOut=1");
    }

    // Only pages inside /docs; anything else goes to the docs home page.
    private static string SafeReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl)
            || !returnUrl.StartsWith(BasePath + "/", StringComparison.Ordinal)
            || returnUrl.Contains("//")
            || returnUrl.Contains('\\')
            || returnUrl.StartsWith(BasePath + "/login", StringComparison.OrdinalIgnoreCase))
            return BasePath + "/";

        return returnUrl;
    }
}
