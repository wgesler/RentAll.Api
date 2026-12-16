using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;

namespace RentAll.Domain.Managers;

/// <summary>
/// Get Started form requests: saved with the logo, announced to RentAll by email, and reviewed by Super Admins, who convert them into Organizations or decline them.
/// </summary>
public partial class ClientRequestManager : IClientRequestManager
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IFileAttachmentHelper _fileAttachmentHelper;
    private readonly IEmailService _emailService;

    public ClientRequestManager(IOrganizationRepository organizationRepository, IFileAttachmentHelper fileAttachmentHelper, IEmailService emailService)
    {
        _organizationRepository = organizationRepository;
        _fileAttachmentHelper = fileAttachmentHelper;
        _emailService = emailService;
    }
}
