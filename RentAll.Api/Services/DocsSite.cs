using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.FileProviders;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;

namespace RentAll.Api.Services;

/// <summary>
/// The User Guide and API reference at /docs. The User Guide is behind the RentAll login; the API reference and the docs home page are open to everyone.
/// The deploy builds the sites into the DocsSite folder; /docs/login checks a RentAll email and password and sets a docs-only cookie.
/// </summary>
public static class DocsSite
{
    public const string Scheme = "DocsCookie";
    public const string BasePath = "/docs";
    private static readonly TimeSpan LoginRateWindow = TimeSpan.FromMinutes(15);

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
        var siteRoot = Path.Combine(AppContext.BaseDirectory, "DocsSite");

        app.Map(BasePath, docs =>
        {
            docs.Map("/login", login => login.Run(HandleLoginAsync));
            docs.Map("/logout", logout => logout.Run(HandleLogoutAsync));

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
        });
    }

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
        var siteRoot = Path.Combine(AppContext.BaseDirectory, "DocsSite");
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
        var authManager = context.RequestServices.GetRequiredService<AuthManager>();
        var user = await userRepository.GetUserByEmailAsync(email);
        if (user == null || !user.IsActive || !await authManager.VerifyPasswordAsync(user.UserId, password))
        {
            context.Response.Redirect(failedUrl);
            return;
        }

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}".Trim())
        ], Scheme);
        await context.SignInAsync(Scheme, new ClaimsPrincipal(identity));
        context.Response.Redirect(returnUrl);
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
