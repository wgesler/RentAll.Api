using Microsoft.AspNetCore.Authorization;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;

namespace RentAll.Api.Controllers
{
    [ApiController]
    [Route("api/organization")]
    [Authorize]
    public partial class OrganizationController : BaseController
    {
        private readonly IOrganizationManager _organizationManager;
        private readonly IOfficeManager _officeManager;
        private readonly IAccountingManager _accountingManager;
        private readonly IAccountingRepository _accountingRepository;
        private readonly IOrganizationRepository _organizationRepository;
        private readonly IUserRepository _userRepository;
        private readonly IFileService _fileService;
        private readonly IFileAttachmentHelper _fileAttachmentHelper;
        private readonly IBankAccountManager _bankAccountManager;
        private readonly ILogger<OrganizationController> _logger;

        public OrganizationController(IOrganizationManager organizationManager, IOfficeManager officeManager, IAccountingManager accountingManager, IAccountingRepository accountingRepository, IOrganizationRepository organizationRepository, IUserRepository userRepository, IFileService fileService, IFileAttachmentHelper fileAttachmentHelper, IBankAccountManager bankAccountManager, ILogger<OrganizationController> logger)
        {
            _organizationManager = organizationManager;
            _officeManager = officeManager;
            _accountingManager = accountingManager;
            _accountingRepository = accountingRepository;
            _organizationRepository = organizationRepository;
            _userRepository = userRepository;
            _fileService = fileService;
            _fileAttachmentHelper = fileAttachmentHelper;
            _bankAccountManager = bankAccountManager;
            _logger = logger;
        }

        private async Task<string?> GetOfficeNameAsync(int? officeId)
        {
            if (!officeId.HasValue)
                return null;
            var office = await _organizationRepository.GetOfficeByIdAsync(officeId.Value, CurrentOrganizationId);
            return office?.Name;
        }

        private async Task<bool> IsPartnerOrganizationAsync(Guid organizationId)
        {
            var organization = await _organizationRepository.GetOrganizationByIdAsync(organizationId);
            return organization != null && organization.OrganizationType == OrganizationType.Partner;
        }

        private async Task<bool> HasFeatureAccessAsync(Guid organizationId, FeatureType featureType)
        {
            if (organizationId == Guid.Empty)
                return false;

            var features = await _organizationRepository.GetFeaturesByOrganizationIdAsync(organizationId);
            return features.Any(feature => feature.FeatureTypeId == featureType && feature.HasAccess);
        }

        private async Task<bool> RequireOfficeManagementContactAsync(Guid organizationId)
        {
            if (await IsPartnerOrganizationAsync(organizationId))
                return false;

            return await HasFeatureAccessAsync(organizationId, FeatureType.Management);
        }
    }
}
