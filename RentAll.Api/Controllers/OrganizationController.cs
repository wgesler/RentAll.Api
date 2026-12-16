using Microsoft.AspNetCore.Authorization;
using RentAll.Domain.Helpers;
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
        private readonly IClientRequestManager _clientRequestManager;
        private readonly IOfficeManager _officeManager;
        private readonly IAccountingManager _accountingManager;
        private readonly IAccountingRepository _accountingRepository;
        private readonly IOrganizationRepository _organizationRepository;
        private readonly IUserRepository _userRepository;
        private readonly IFileService _fileService;
        private readonly IFileAttachmentHelper _fileAttachmentHelper;
        private readonly IBankAccountManager _bankAccountManager;
        private readonly ILogger<OrganizationController> _logger;

        public OrganizationController(IOrganizationManager organizationManager, IClientRequestManager clientRequestManager, IOfficeManager officeManager, IAccountingManager accountingManager, IAccountingRepository accountingRepository, IOrganizationRepository organizationRepository, IUserRepository userRepository, IFileService fileService, IFileAttachmentHelper fileAttachmentHelper, IBankAccountManager bankAccountManager, ILogger<OrganizationController> logger)
        {
            _organizationManager = organizationManager;
            _clientRequestManager = clientRequestManager;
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

        // A user who can change its own access picks from every office, whatever role it has switched to.
        private async Task<bool> CanChangeOwnAccessAsync()
        {
            var user = await _userRepository.GetUserByIdAsync(CurrentUser);
            return user != null && DefaultOrgAdmin.CanChangeOwnAccess(user);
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

        private bool HasOfficeAccess(int officeId)
            => CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(officeId.ToString());

        /// <summary>Office Admins see the Office and Accounting Office settings of their own offices only.</summary>
        private bool CanViewOfficeSettings(int officeId)
            => IsSuperAdmin() || IsAdmin() || !IsOfficeAdmin() || HasOfficeAccess(officeId);

        /// <summary>Admins change any office; Office Admins and Partner Admins change their own offices only.</summary>
        private bool CanEditOfficeSettings(int officeId)
            => IsSuperAdmin() || IsAdmin() || ((IsOfficeAdmin() || HasUserGroup(RoleType.PartnerAdmin)) && HasOfficeAccess(officeId));

        private ObjectResult OfficeSettingsDenied()
            => StatusCode(StatusCodes.Status403Forbidden, "You can only open and change the settings of your own office.");

        private async Task<bool> RequireOfficeManagementContactAsync(Guid organizationId)
        {
            if (await IsPartnerOrganizationAsync(organizationId))
                return false;

            return await HasFeatureAccessAsync(organizationId, FeatureType.Management);
        }
    }
}
