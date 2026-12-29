using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using RentAll.Api.Filters;
using RentAll.Api.HostedServices;
using RentAll.Api.Logging;
using RentAll.Api.Middleware;
using RentAll.Api.Services;
using RentAll.Domain.Configuration;
using RentAll.Domain.Interfaces.Auth;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Infrastructure.Configuration;
using RentAll.Infrastructure.HealthChecks;
using RentAll.Infrastructure.Repositories.Accounting;
using RentAll.Infrastructure.Repositories.Admin;
using RentAll.Infrastructure.Repositories.Common;
using RentAll.Infrastructure.Repositories.Contacts;
using RentAll.Infrastructure.Repositories.Documents;
using RentAll.Infrastructure.Repositories.Emails;
using RentAll.Infrastructure.Repositories.Health;
using RentAll.Infrastructure.Repositories.Leads;
using RentAll.Infrastructure.Repositories.Logging;
using RentAll.Infrastructure.Repositories.Maintenances;
using RentAll.Infrastructure.Repositories.Organizations;
using RentAll.Infrastructure.Repositories.Partners;
using RentAll.Infrastructure.Repositories.Properties;
using RentAll.Infrastructure.Repositories.Reservations;
using RentAll.Infrastructure.Repositories.Tickets;
using RentAll.Infrastructure.Repositories.Users;
using RentAll.Infrastructure.Services;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

// RentAll API host: services, middleware and endpoints are configured below.
// Every date, number and currency the API turns into text uses one fixed culture (en-US),
// never the server's regional settings, so stored text like "Rental Fee (12/01-12/31)" is always the same.
// useUserOverride: false ignores any Windows region customizations (such as a changed date separator).
var fixedCulture = new System.Globalization.CultureInfo("en-US", useUserOverride: false);
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = fixedCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = fixedCulture;
System.Globalization.CultureInfo.CurrentCulture = fixedCulture;
System.Globalization.CultureInfo.CurrentUICulture = fixedCulture;

var builder = WebApplication.CreateBuilder(args);

// Get some app settings and bind to IOptions<AppSettings>
var appSettingsSection = builder.Configuration.GetSection("AppSettings");
builder.Services.Configure<AppSettings>(appSettingsSection);
// Stop at startup (with a message naming the setting) if the RentAll database connection is missing, instead of failing on the first request.
var rentAllConnectionString = (appSettingsSection.Get<AppSettings>() ?? new AppSettings()).GetRentAllConnectionString();
SqlConnectionExtensions.UseErrorLogConnection(rentAllConnectionString);
// Resolve AppSettings from configured options so injected AppSettings has Environment, etc.
builder.Services.AddScoped(sp => sp.GetRequiredService<IOptions<AppSettings>>().Value);

// Configure Storage Settings
var storageSettings = builder.Configuration.GetSection("StorageSettings");
builder.Services.Configure<StorageSettings>(storageSettings);

// Configure SendGrid settings
var sendGridSettings = builder.Configuration.GetSection("SendGridSettings");
builder.Services.Configure<SendGridSettings>(sendGridSettings);
builder.Services.Configure<NumberSettings>(builder.Configuration.GetSection("NumberSettings"));
builder.Services.Configure<ExchangeRateSettings>(builder.Configuration.GetSection("ExchangeRateSettings"));

// Configure DocuSign settings
var docuSignSettings = builder.Configuration.GetSection("DocuSignSettings");
builder.Services.Configure<DocuSignSettings>(docuSignSettings);

builder.Services.Configure<ImageUploadSettings>(builder.Configuration.GetSection("ImageUpload"));
builder.Services.Configure<ExternalIntakeSettings>(builder.Configuration.GetSection("ExternalIntakeSettings"));
builder.Services.Configure<DocumentIntelligenceSettings>(builder.Configuration.GetSection("DocumentIntelligenceSettings"));
builder.Services.Configure<EncryptionSettings>(builder.Configuration.GetSection("EncryptionSettings"));
builder.Services.AddSingleton<IFeatureFlagService, FeatureFlagService>();
builder.Services.Configure<ApplicationLoggingSettings>(builder.Configuration.GetSection("ApplicationLogging"));
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IApplicationLogQueue, ApplicationLogQueue>();
builder.Services.AddSingleton<ILoggerProvider, ApplicationLogLoggerProvider>();

var allowedHosts = appSettingsSection.GetSection("AllowedHostNames").Get<string[]>()!;
var environment = appSettingsSection.GetSection("Environment").Get<string>()!;
var isDev = environment.ToLower() == "development";

// Add services to the container.
builder.Services.AddControllers(options =>
    {
        options.Filters.Add<ControllerExceptionLoggingFilter>();
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(allowedHosts)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// Configure Database Connection
builder.Services.AddScoped<IDatabaseConnectionFactory, DatabaseConnectionFactory>();

// Configure Health Checks
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: new[] { "db", "sql", "ready" });

// Configure JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
// No fallback key: User Secrets locally, JwtSettings__SecretKey (Key Vault reference) in Azure. Missing or blank stops startup.
var secretKey = jwtSettings["SecretKey"];
if (string.IsNullOrWhiteSpace(secretKey))
    throw new InvalidOperationException("JwtSettings:SecretKey is not configured. Set it in User Secrets (local) or as the JwtSettings__SecretKey app setting (Azure).");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
    };
})
// The User Guide and API reference at /docs sign in with a separate cookie (see DocsSite).
.AddDocsSiteCookie();

// Register services
builder.Services.AddScoped<IAuthManager, AuthManager>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IAuthTokenService, AuthTokenService>();
builder.Services.AddScoped<IDailyQuoteService, DailyQuoteService>();
builder.Services.AddScoped<ICalendarService, CalendarService>();
builder.Services.AddScoped<IEmailService, SendGridEmailService>();
// Every Number request/response is logged in full: NumberMessageLog when it works, Accounting Error log when it fails (see NumberHttpLoggingHandler).
builder.Services.AddTransient<NumberHttpLoggingHandler>();
builder.Services.AddHttpClient(nameof(NumberService)).AddHttpMessageHandler<NumberHttpLoggingHandler>();
builder.Services.AddScoped<INumberService, NumberService>();
builder.Services.AddScoped<IPaymentGateway, NumberPaymentGateway>();
builder.Services.AddScoped<IPaymentGatewayProvider, PaymentGatewayProvider>();
builder.Services.AddScoped<IExternalApiKeyService, ExternalApiKeyService>();
builder.Services.AddScoped<IDocumentIntelligenceService, DocumentIntelligenceService>();
builder.Services.AddScoped<ReceiptExtractEnrichmentService>();
builder.Services.AddScoped<CreditReportService>();
// Some photo hosts (Wikimedia, CDNs) refuse downloads that don't say who they are, so the downloader sends a User-Agent.
builder.Services.AddHttpClient(nameof(FileUrlImporter), client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("RentAll/1.0 (+https://rentallexchange.com)");
});
builder.Services.AddScoped<IFileUrlImporter, FileUrlImporter>();
builder.Services.AddScoped<IPropertyUploadLogManager, PropertyUploadLogManager>();
builder.Services.AddHttpClient(nameof(DocuSignService));
builder.Services.AddScoped<IDocuSignService, DocuSignService>();
builder.Services.AddHttpClient(nameof(ExchangeRateService), client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddScoped<IExchangeRateService, ExchangeRateService>();
builder.Services.AddScoped<IEncryptionService, EncryptionService>();

// Configure File Storage Service (FileSystem or AzureBlob)
var storageConfig = builder.Configuration.GetSection("StorageSettings");
var storageProvider = storageConfig["Provider"] ?? "FileSystem";

if (string.Equals(storageProvider, "AzureBlob", StringComparison.OrdinalIgnoreCase))
{
    // Register Azure Blob Service Client
    // Read configuration directly to avoid scoped service resolution in singleton factory
    var connectionString = storageConfig["AzureBlobConnectionString"];
    var baseUrl = storageConfig["AzureBlobBaseUrl"];
    var accountName = storageConfig["AzureBlobAccountName"];

    builder.Services.AddSingleton(sp =>
    {
        // Prefer connection string locally (or whenever provided) - avoids DefaultAzureCredential issues
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            return new BlobServiceClient(connectionString);
        }

        // Otherwise fall back to managed identity / DefaultAzureCredential
        // Extract account name from BaseUrl if not explicitly provided
        if (string.IsNullOrWhiteSpace(accountName) && !string.IsNullOrWhiteSpace(baseUrl))
        {
            var uri = new Uri(baseUrl);
            accountName = uri.Host.Split('.')[0];
        }

        if (string.IsNullOrWhiteSpace(accountName))
            throw new InvalidOperationException("AzureBlobAccountName or AzureBlobBaseUrl is required when using managed identity.");

        var blobUri = new Uri($"https://{accountName}.blob.core.windows.net");
        return new BlobServiceClient(blobUri, new DefaultAzureCredential());
    });

    // Register Azure Blob Storage Service
    builder.Services.AddScoped<IFileService, AzureBlobStorageService>();
}
else
{
    // Register File System Storage Service (default)
    builder.Services.AddScoped<IFileService>(sp =>
    {
        var hostEnv = sp.GetRequiredService<IWebHostEnvironment>();
        var appSettings = sp.GetRequiredService<AppSettings>();
        var logger = sp.GetRequiredService<ILogger<FileService>>();
        var wwwRootPath = hostEnv.WebRootPath ?? Path.Combine(hostEnv.ContentRootPath, "wwwroot");
        return new FileService(wwwRootPath, appSettings, sp.GetRequiredService<IOptions<ImageUploadSettings>>(), sp.GetRequiredService<IOptions<StorageSettings>>(), logger);
    });
}

builder.Services.AddScoped<IFileAttachmentHelper, FileAttachmentHelper>();
builder.Services.AddScoped<IAdminStorageRepository, AdminStorageRepository>();
builder.Services.AddScoped<StoragePathRepairService>();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<IPdfGenerationService, PdfGenerationService>();

builder.Services.AddScoped<IContactManager, ContactManager>();
builder.Services.AddScoped<IPropertyManager, PropertyManager>();
builder.Services.AddScoped<IEmailManager, EmailManager>();
builder.Services.AddScoped<IOrganizationManager, OrganizationManager>();
builder.Services.AddScoped<IClientRequestManager, ClientRequestManager>();
builder.Services.AddScoped<IAccountingManager, AccountingManager>();
builder.Services.AddScoped<IReportManager, ReportManager>();
builder.Services.AddScoped<IMaintenanceManager, MaintenanceManager>();
builder.Services.AddScoped<ICalendarManager, CalendarManager>();
builder.Services.AddScoped<IReservationManager, ReservationManager>();
builder.Services.AddScoped<IPaymentGatewayManager, PaymentGatewayManager>();
builder.Services.AddScoped<IESignatureManager, ESignatureManager>();
builder.Services.AddScoped<IDocumentManager, DocumentManager>();
builder.Services.AddScoped<ILeadManager, LeadManager>();
builder.Services.AddScoped<ITicketManager, TicketManager>();
builder.Services.AddScoped<IJournalEntrySyncJobManager, JournalEntrySyncJobManager>();
builder.Services.AddScoped<IExternalAccessManager, ExternalAccessManager>();
builder.Services.AddScoped<IBankAccountManager, BankAccountManager>();
builder.Services.AddScoped<IOfficeManager, OfficeManager>();

builder.Services.AddScoped<IOrganizationRepository, OrganizationRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

builder.Services.AddScoped<IPropertyRepository, PropertyRepository>();
builder.Services.AddScoped<IContactRepository, ContactRepository>();
builder.Services.AddScoped<IReservationRepository, ReservationRepository>();
builder.Services.AddScoped<ICommonRepository, CommonRepository>();
builder.Services.AddScoped<IEmailRepository, EmailRepository>();
builder.Services.AddScoped<ILeadRepository, LeadRepository>();
builder.Services.AddScoped<IPartnerRepository, PartnerRepository>();

builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<IPhotoRepository, PhotoRepository>();
builder.Services.AddScoped<IAccountingRepository, AccountingRepository>();
builder.Services.AddScoped<IJournalEntryRepository, JournalEntryRepository>();
builder.Services.AddScoped<IMaintenanceRepository, MaintenanceRepository>();
builder.Services.AddScoped<ITicketRepository, TicketRepository>();
builder.Services.AddScoped<ILoggingRepository, LoggingRepository>();
builder.Services.AddScoped<IHealthRepository, HealthRepository>();

builder.Services.AddHostedService<ApplicationLogHostedService>();
builder.Services.AddHostedService<ExternalPropertyPhotoImportHostedService>();
builder.Services.AddHostedService<SchedulingHostedService>();

// Configure Swagger/OpenAPI with JWT support
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "RentAll API", Version = "v1" });
    var bearerSecurityScheme = new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token in the text input below.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    };
    c.AddSecurityDefinition("Bearer", bearerSecurityScheme);
});

var app = builder.Build();

// The User Guide and API reference at /docs, behind the RentAll login.
app.UseDocsSite();

// Configure the HTTP request pipeline.
//app.UseHttpsRedirection();

// Enable static files (for images, logos, etc.)
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (ctx.File.Name == "index.html")
        {
            ctx.Context.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0";
            ctx.Context.Response.Headers["Pragma"] = "no-cache";
            ctx.Context.Response.Headers["Expires"] = "0";
        }
    }
});
// Enable CORS (must be before UseAuthentication and UseAuthorization)
app.UseCors();

// Enable Swagger in all environments
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "RentAll API v1");
    c.DisplayRequestDuration();
});

app.UseMiddleware<SlowRequestLoggingMiddleware>();
app.UseMiddleware<GlobalExceptionLoggingMiddleware>();

// Map Health Check endpoints
app.MapGet("/version", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";

    var path = Path.Combine(
        AppContext.BaseDirectory, "build-version.json");

    if (!File.Exists(path))
        return Results.NotFound();

    return Results.File(path, "application/json");
}).AllowAnonymous();

app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
