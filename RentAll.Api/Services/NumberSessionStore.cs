using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models.Accounting;
using RentAll.Infrastructure.Services;

namespace RentAll.Api.Services;

/// <summary>
/// Runs Number calls for an office with its stored session key (Accounting.NumberCredential) and the office's
/// Merchant ID. Same rules as the reservation payment calls: if Number rejects the key (5030 expired, 5050 IP
/// changed), authenticate once more and retry once. Only once: Number locks the IP after 6 failed sign-ins in a row.
/// </summary>
public class NumberSessionStore
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IAccountingRepository _accountingRepository;
    private readonly INumberService _numberService;
    private readonly ILogger<NumberSessionStore> _logger;

    public NumberSessionStore(IOrganizationRepository organizationRepository, IAccountingRepository accountingRepository, INumberService numberService, ILogger<NumberSessionStore> logger)
    {
        _organizationRepository = organizationRepository;
        _accountingRepository = accountingRepository;
        _numberService = numberService;
        _logger = logger;
    }

    public async Task<T> RunAsync<T>(Organization organization, int officeId, Func<NumberSession, Task<T>> call, CancellationToken cancellationToken)
    {
        var session = await GetSessionAsync(organization, officeId, forceRefresh: false, cancellationToken);
        try
        {
            return await call(session);
        }
        catch (NumberSessionExpiredException ex)
        {
            _logger.LogWarning("[Number SessionRejected] OfficeId={OfficeId} ErrCode={ErrCode}; authenticating again", officeId, ex.ErrCode);
            session = await GetSessionAsync(organization, officeId, forceRefresh: true, cancellationToken);
            return await call(session);
        }
    }

    private async Task<NumberSession> GetSessionAsync(Organization organization, int officeId, bool forceRefresh, CancellationToken cancellationToken)
    {
        // Every Number call sends the office's own Merchant ID (Accounting Office settings), not the login's first merchant.
        var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(organization.OrganizationId, officeId);
        if (accountingOffice?.MerchId is not > 0)
            throw new InvalidOperationException("The Number Merchant ID is not set up for this office. Add it in the accounting office's Client Billing Methods.");
        var merchId = accountingOffice.MerchId.Value;

        // The stored procedure deletes a key once its ExpiresOn passes, so a null read means sign in again.
        var credential = await _accountingRepository.GetNumberCredentialByOfficeIdAsync(organization.OrganizationId, officeId);
        if (credential == null || forceRefresh)
        {
            var office = await _organizationRepository.GetOfficeByIdAsync(officeId, organization.OrganizationId);
            var officeKeyVaultName = StoragePathBuilder.OfficeKeyVaultName(office?.Name);
            var created = await _numberService.CreateSessionAsync(organization.GetNumberAcctCodeKeyVaultSecretName(officeKeyVaultName), organization.GetNumberTokenKeyVaultSecretName(officeKeyVaultName), cancellationToken);
            var fresh = new NumberCredential
            {
                OrganizationId = organization.OrganizationId,
                OfficeId = officeId,
                SessKey = created.SessKey,
                MerchId = created.MerchId,
                ExpiresOn = created.ExpiresOn
            };
            credential = credential == null
                ? await _accountingRepository.AddNumberCredentialAsync(fresh)
                : await _accountingRepository.UpdateNumberCredentialByOfficeIdAsync(fresh);
        }

        if (string.IsNullOrWhiteSpace(credential.SessKey))
            throw new InvalidOperationException("Number session was not stored for this office.");

        return new NumberSession { SessKey = credential.SessKey, MerchId = merchId, ExpiresOn = credential.ExpiresOn };
    }
}
