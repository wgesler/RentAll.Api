using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using RentAll.Api.Services;
using RentAll.Domain.Configuration;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;

namespace RentAll.Api.Controllers
{

    [ApiController]
    [Route("api/reservation")]
    [Authorize]
    public partial class ReservationController : BaseController
    {
        private readonly IOrganizationManager _organizationManager;
        private readonly IOrganizationRepository _organizationRepository;
        private readonly IReservationRepository _reservationRepository;
        private readonly IReservationManager _reservationManager;
        private readonly IPaymentGatewayManager _paymentGatewayManager;
        private readonly IAccountingManager _accountingManager;
        private readonly IPropertyRepository _propertyRepository;
        private readonly IContactRepository _contactRepository;
        private readonly IContactManager _contactManager;
        private readonly IExternalApiKeyService _externalApiKeyService;
        private readonly ExternalPropertyUploadLogService _externalPropertyUploadLogService;
        private readonly ExternalPropertyOwnerContactResolver _externalPropertyOwnerContactResolver;
        private readonly IFileAttachmentHelper _fileAttachmentHelper;
        private readonly IFileService _fileService;
        private readonly ILogger<ReservationController> _logger;

        public ReservationController(
            IOrganizationManager organizationManager,
            IOrganizationRepository organizationRepository,
            IReservationRepository reservationRepository,
            IReservationManager reservationManager,
            IPaymentGatewayManager paymentGatewayManager,
            IAccountingManager accountingManager,
            IPropertyRepository propertyRepository,
            IContactRepository contactRepository,
            IContactManager contactManager,
            IExternalApiKeyService externalApiKeyService,
            ExternalPropertyUploadLogService externalPropertyUploadLogService,
            ExternalPropertyOwnerContactResolver externalPropertyOwnerContactResolver,
            IFileAttachmentHelper fileAttachmentHelper,
            IFileService fileService,
            ILogger<ReservationController> logger)
        {
            _organizationManager = organizationManager;
            _organizationRepository = organizationRepository;
            _reservationRepository = reservationRepository;
            _reservationManager = reservationManager;
            _paymentGatewayManager = paymentGatewayManager;
            _accountingManager = accountingManager;
            _propertyRepository = propertyRepository;
            _contactRepository = contactRepository;
            _contactManager = contactManager;
            _externalApiKeyService = externalApiKeyService;
            _externalPropertyUploadLogService = externalPropertyUploadLogService;
            _externalPropertyOwnerContactResolver = externalPropertyOwnerContactResolver;
            _fileAttachmentHelper = fileAttachmentHelper;
            _fileService = fileService;
            _logger = logger;
        }
    }
}
