using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

public partial class PaymentGatewayManager : IPaymentGatewayManager
{
    private readonly IPaymentGatewayProvider _paymentGatewayProvider;
    private readonly IAccountingManager _accountingManager;
    private readonly IAccountingRepository _accountingRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IContactRepository _contactRepository;
    private readonly IContactManager _contactManager;
    private readonly IReservationRepository _reservationRepository;
    private readonly IEmailRepository _emailRepository;
    private readonly IUserRepository _userRepository;
    private readonly IEmailManager _emailManager;
    private readonly IFileService _fileService;
    private readonly SendGridSettings _sendGridSettings;
    private readonly NumberSettings _numberSettings;
    private readonly ILogger<PaymentGatewayManager> _logger;

    public PaymentGatewayManager(IPaymentGatewayProvider paymentGatewayProvider, IAccountingManager accountingManager, IAccountingRepository accountingRepository, IOrganizationRepository organizationRepository, IContactRepository contactRepository, IContactManager contactManager, IReservationRepository reservationRepository, IEmailRepository emailRepository, IUserRepository userRepository, IEmailManager emailManager, IFileService fileService, IOptions<SendGridSettings> sendGridSettings, IOptions<NumberSettings> numberSettings, ILogger<PaymentGatewayManager> logger)
    {
        _paymentGatewayProvider = paymentGatewayProvider;
        _accountingManager = accountingManager;
        _accountingRepository = accountingRepository;
        _organizationRepository = organizationRepository;
        _contactRepository = contactRepository;
        _contactManager = contactManager;
        _reservationRepository = reservationRepository;
        _emailRepository = emailRepository;
        _userRepository = userRepository;
        _emailManager = emailManager;
        _fileService = fileService;
        _sendGridSettings = sendGridSettings.Value;
        _numberSettings = numberSettings.Value;
        _logger = logger;
    }
}
