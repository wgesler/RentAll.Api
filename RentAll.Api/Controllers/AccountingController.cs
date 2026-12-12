using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Accounting.JournalEntries;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;

namespace RentAll.Api.Controllers
{
    [ApiController]
    [Route("api/accounting")]
    [Authorize]
    public partial class AccountingController : BaseController
    {
        private readonly IAccountingRepository _accountingRepository;
        private readonly IJournalEntryRepository _journalEntryRepository;
        private readonly IMaintenanceRepository _maintenanceRepository;
        private readonly IReservationRepository _reservationRepository;
        private readonly IOrganizationRepository _organizationRepository;
        private readonly IOrganizationManager _organizationManager;
        private readonly IAccountingManager _accountingManager;
        private readonly IJournalEntrySyncJobManager _journalEntrySyncJobManager;
        private readonly IExchangeRateService _exchangeRateService;
        private readonly IFileService _fileService;
        private readonly IFileAttachmentHelper _fileAttachmentHelper;
        private readonly IAuthManager _authManager;
        private readonly ILogger<AccountingController> _logger;

        public AccountingController(
            IAccountingRepository accountingRepository,
            IJournalEntryRepository journalEntryRepository,
            IMaintenanceRepository maintenanceRepository,
            IReservationRepository reservationRepository,
            IOrganizationRepository organizationRepository,
            IOrganizationManager organizationManager,
            IAccountingManager accountingManager,
            IJournalEntrySyncJobManager journalEntrySyncJobManager,
            IExchangeRateService exchangeRateService,
            IFileService fileService,
            IFileAttachmentHelper fileAttachmentHelper,
            IAuthManager authManager,
            ILogger<AccountingController> logger)
        {
            _accountingRepository = accountingRepository;
            _journalEntryRepository = journalEntryRepository;
            _maintenanceRepository = maintenanceRepository;
            _reservationRepository = reservationRepository;
            _organizationRepository = organizationRepository;
            _organizationManager = organizationManager;
            _accountingManager = accountingManager;
            _journalEntrySyncJobManager = journalEntrySyncJobManager;
            _exchangeRateService = exchangeRateService;
            _fileService = fileService;
            _fileAttachmentHelper = fileAttachmentHelper;
            _authManager = authManager;
            _logger = logger;
        }
    }
}
