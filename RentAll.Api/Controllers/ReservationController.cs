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
        private readonly IAccountingManager _accountingManager;
        private readonly IPropertyRepository _propertyRepository;
        private readonly IContactRepository _contactRepository;
        private readonly IContactManager _contactManager;
        private readonly IExternalAccessManager _externalAccessManager;
        private readonly IPropertyUploadLogManager _propertyUploadLogManager;
        private readonly IFileAttachmentHelper _fileAttachmentHelper;
        private readonly IFileService _fileService;
        private readonly IEmailManager _emailManager;
        private readonly ILogger<ReservationController> _logger;

        public ReservationController(
            IOrganizationManager organizationManager,
            IOrganizationRepository organizationRepository,
            IReservationRepository reservationRepository,
            IReservationManager reservationManager,
            IAccountingManager accountingManager,
            IPropertyRepository propertyRepository,
            IContactRepository contactRepository,
            IContactManager contactManager,
            IExternalAccessManager externalAccessManager,
            IPropertyUploadLogManager propertyUploadLogManager,
            IFileAttachmentHelper fileAttachmentHelper,
            IFileService fileService,
            IEmailManager emailManager,
            ILogger<ReservationController> logger)
        {
            _organizationManager = organizationManager;
            _organizationRepository = organizationRepository;
            _reservationRepository = reservationRepository;
            _reservationManager = reservationManager;
            _accountingManager = accountingManager;
            _propertyRepository = propertyRepository;
            _contactRepository = contactRepository;
            _contactManager = contactManager;
            _externalAccessManager = externalAccessManager;
            _propertyUploadLogManager = propertyUploadLogManager;
            _fileAttachmentHelper = fileAttachmentHelper;
            _fileService = fileService;
            _emailManager = emailManager;
            _logger = logger;
        }
    }
}
