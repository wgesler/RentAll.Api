using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;

namespace RentAll.Api.Controllers
{
    [ApiController]
    [Route("api/common")]
    [AllowAnonymous]
    public partial class CommonController : BaseController
    {
        private readonly AppSettings _appSettings;
        private readonly IDailyQuoteService _dailyQuoteService;
        private readonly ICalendarService _calendarService;
        private readonly ICalendarManager _calendarManager;
        private readonly ICommonRepository _commonRepository;
        private readonly ILeadRepository _leadRepository;
        private readonly ILeadManager _leadManager;
        private readonly IContactManager _contactManager;
        private readonly IContactRepository _contactRepository;
        private readonly IPropertyManager _propertyManager;
        private readonly IOrganizationRepository _organizationRepository;
        private readonly IOrganizationManager _organizationManager;
        private readonly IClientRequestManager _clientRequestManager;
        private readonly IPropertyRepository _propertyRepository;
        private readonly IFileAttachmentHelper _fileAttachmentHelper;
        private readonly IPdfGenerationService _pdfGenerationService;
        private readonly IFeatureFlagService _featureFlagService;
        private readonly IEmailService _emailService;
        private readonly SendGridSettings _sendGridSettings;
        private readonly ILogger<CommonController> _logger;

        public CommonController(
            IOptions<AppSettings> options,
            IDailyQuoteService dailyQuoteService,
            ICalendarService calendarService,
            ICommonRepository commonRepository,
            ILeadRepository leadRepository,
            ILeadManager leadManager,
            IContactManager contactManager,
            IContactRepository contactRepository,
            IPropertyManager propertyManager,
            IOrganizationRepository organizationRepository,
            IOrganizationManager organizationManager,
            IClientRequestManager clientRequestManager,
            ICalendarManager calendarManager,
            IPropertyRepository propertyRepository,
            IFileAttachmentHelper fileAttachmentHelper,
            IPdfGenerationService pdfGenerationService,
            IFeatureFlagService featureFlagService,
            IEmailService emailService,
            IOptions<SendGridSettings> sendGridSettings,
            ILogger<CommonController> logger)
        {
            _appSettings = options.Value;
            _dailyQuoteService = dailyQuoteService;
            _calendarService = calendarService;
            _commonRepository = commonRepository;
            _leadRepository = leadRepository;
            _leadManager = leadManager;
            _contactManager = contactManager;
            _contactRepository = contactRepository;
            _propertyManager = propertyManager;
            _organizationRepository = organizationRepository;
            _organizationManager = organizationManager;
            _clientRequestManager = clientRequestManager;
            _calendarManager = calendarManager;
            _propertyRepository = propertyRepository;
            _fileAttachmentHelper = fileAttachmentHelper;
            _pdfGenerationService = pdfGenerationService;
            _featureFlagService = featureFlagService;
            _emailService = emailService;
            _sendGridSettings = sendGridSettings.Value;
            _logger = logger;
        }
    }
}
