using Microsoft.AspNetCore.Authorization;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;

namespace RentAll.Api.Controllers;

[ApiController]
[Route("api/ticket")]
[Authorize]
public partial class TicketController : BaseController
{
    #region Fields
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IOrganizationManager _organizationManager;
    private readonly ITicketRepository _ticketRepository;
    private readonly IEmailManager _emailManager;
    private readonly ITicketManager _ticketManager;
    private readonly IFileAttachmentHelper _fileAttachmentHelper;
    private readonly IFileService _fileService;
    private readonly ILogger<TicketController> _logger;
    #endregion

    #region Constructor
    public TicketController(
        IOrganizationRepository organizationRepository,
        IOrganizationManager organizationManager,
        ITicketRepository ticketRepository,
        IEmailManager emailManager,
        ITicketManager ticketManager,
        IFileAttachmentHelper fileAttachmentHelper,
        IFileService fileService,
        ILogger<TicketController> logger)
    {
        _organizationRepository = organizationRepository;
        _organizationManager = organizationManager;
        _ticketRepository = ticketRepository;
        _emailManager = emailManager;
        _ticketManager = ticketManager;
        _fileAttachmentHelper = fileAttachmentHelper;
        _fileService = fileService;
        _logger = logger;
    }
    #endregion
}
