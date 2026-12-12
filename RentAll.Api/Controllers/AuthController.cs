using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Interfaces.Auth;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;

namespace RentAll.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
public partial class AuthController : BaseController
{
    protected readonly IAuthManager _authManager;
    protected readonly IAuthTokenService _tokenService;
    protected readonly IUserRepository _userRepository;
    protected readonly IOrganizationRepository _organizationRepository;
    protected readonly IPasswordHasher _passwordHasher;
    protected readonly IFileService _fileService;
    protected readonly IFileAttachmentHelper _fileAttachmentHelper;
    protected readonly IConfiguration _configuration;
    protected readonly IEmailService _emailService;
    protected readonly AppSettings _appSettings;
    protected readonly ILogger<AuthController> _logger;

    public AuthController(
        IAuthManager authManager,
        IAuthTokenService tokenService,
        IUserRepository userRepository,
        IOrganizationRepository organizationRepository,
        IPasswordHasher passwordHasher,
        IFileService fileService,
        IFileAttachmentHelper fileAttachmentHelper,
        IConfiguration configuration,
        IEmailService emailService,
        IOptions<AppSettings> appSettings,
        ILogger<AuthController> logger)
    {
        _authManager = authManager;
        _tokenService = tokenService;
        _userRepository = userRepository;
        _organizationRepository = organizationRepository;
        _passwordHasher = passwordHasher;
        _fileService = fileService;
        _fileAttachmentHelper = fileAttachmentHelper;
        _configuration = configuration;
        _emailService = emailService;
        _appSettings = appSettings.Value;
        _logger = logger;
    }

    protected int GetExpiresInSeconds()
    {
        var jwtSettings = _configuration.GetSection("JwtSettings");
        var expirationMinutes = int.Parse(jwtSettings["ExpirationMinutes"] ?? "60");
        return expirationMinutes * 60; // Convert minutes to seconds
    }
}
