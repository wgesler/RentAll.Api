using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Accounting;
using RentAll.Domain.Models.PaymentGateways;
using System.Globalization;

namespace RentAll.Infrastructure.Services;

/// <summary>
/// The Number (EasyPay) payment gateway. Everything Number-specific stays here: sessions, Merchant ID, query syntax
/// and Number's models. Status values pass through as Number's own codes.
/// </summary>
public class NumberPaymentGateway : IPaymentGateway
{
    private readonly INumberService _numberService;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IAccountingRepository _accountingRepository;
    private readonly NumberSettings _settings;
    // Number's transaction status code for ACH returns (B=4).
    private const int AchReturnedStatus = 4;

    private readonly ILogger<NumberPaymentGateway> _logger;

    public NumberPaymentGateway(INumberService numberService, IOrganizationRepository organizationRepository, IAccountingRepository accountingRepository, IOptions<NumberSettings> settings, ILogger<NumberPaymentGateway> logger)
    {
        _numberService = numberService;
        _organizationRepository = organizationRepository;
        _accountingRepository = accountingRepository;
        _settings = settings.Value;
        _logger = logger;
    }

    public PaymentIntegrationType IntegrationType => PaymentIntegrationType.Number;

    #region Cards
    public async Task<string> CreateCardFormUrlAsync(Organization organization, int officeId, PaymentGatewayCardForm cardForm, CancellationToken cancellationToken = default)
    {
        var payForm = new NumberPayForm
        {
            OrganizationId = organization.OrganizationId,
            OfficeId = officeId,
            RedirectUrl = cardForm.RedirectUrl,
            ReferenceId = cardForm.ReferenceId,
            ReferenceGuid = cardForm.ReferenceGuid,
            Amount = cardForm.Amount,
            FirstName = cardForm.FirstName,
            LastName = cardForm.LastName,
            Email = cardForm.Email,
            Phone = cardForm.Phone,
            StreetAddress = cardForm.StreetAddress,
            City = cardForm.City,
            State = cardForm.State,
            Zip = cardForm.Zip
        };
        return await RunAsync(organization, officeId, session => _numberService.CreatePayFormUrlAsync(session, payForm, cancellationToken), cancellationToken);
    }

    public async Task<PaymentGatewayCard?> GetSavedCardAsync(Organization organization, int officeId, long cardId, CancellationToken cancellationToken = default)
    {
        var consent = await RunAsync(organization, officeId, session => _numberService.GetConsentAsync(session, cardId, cancellationToken), cancellationToken);
        if (consent == null)
            return null;

        return new PaymentGatewayCard
        {
            Id = consent.Id,
            IsEnabled = consent.IsEnabled,
            CustomerRefId = consent.CustomerRefId,
            ReferenceGuid = consent.RpGuid,
            LastFour = consent.LastFour,
            CardType = consent.CardType,
            ExpDate = consent.ExpDate,
            FirstName = consent.FirstName,
            LastName = consent.LastName
        };
    }

    public async Task<PaymentGatewayChargeResult> ChargeSavedCardAsync(Organization organization, int officeId, PaymentGatewayCardCharge charge, CancellationToken cancellationToken = default)
    {
        var storedCardCharge = new NumberStoredCardCharge
        {
            ConsentId = charge.CardId,
            Amount = charge.Amount,
            ServiceDescription = charge.ServiceDescription,
            ClientRefId = charge.ClientRefId,
            RpGuid = charge.ReferenceGuid,
            User = charge.User
        };
        var result = await RunAsync(organization, officeId, session => _numberService.ChargeStoredCardAsync(session, storedCardCharge, cancellationToken), cancellationToken);
        return ToChargeResult(result);
    }
    #endregion

    #region Bank Accounts
    public async Task<PaymentGatewayBankResult> SaveBankAccountAsync(Organization organization, int officeId, PaymentGatewayBankAccount bankAccount, CancellationToken cancellationToken = default)
    {
        var ach = new NumberAchConsentRequest
        {
            RoutingNumber = bankAccount.RoutingNumber,
            AccountNumber = bankAccount.AccountNumber,
            AccountType = (NumberAchAccountType)(int)bankAccount.AccountType,
            FirstName = bankAccount.FirstName,
            LastName = bankAccount.LastName,
            Email = bankAccount.Email,
            Phone = bankAccount.Phone,
            Address1 = bankAccount.Address1,
            City = bankAccount.City,
            State = bankAccount.State,
            Zip = bankAccount.Zip,
            ServiceDescription = bankAccount.ServiceDescription,
            ClientRefId = bankAccount.ClientRefId,
            RpGuid = bankAccount.ReferenceGuid
        };
        var result = await RunAsync(organization, officeId, session => _numberService.CreateAchConsentAsync(session, ach, cancellationToken), cancellationToken);
        return new PaymentGatewayBankResult
        {
            FunctionOk = result.FunctionOk,
            TxApproved = result.TxApproved,
            BankId = result.ConsentId,
            TxId = result.TxId,
            ErrCode = result.ErrCode,
            ErrMsg = result.ErrMsg,
            RespMsg = result.RespMsg
        };
    }

    public async Task<PaymentGatewayChargeResult> ChargeSavedBankAsync(Organization organization, int officeId, long bankId, decimal amount, CancellationToken cancellationToken = default)
    {
        var result = await RunAsync(organization, officeId, session => _numberService.ChargeBankAccountAsync(session, bankId, amount, cancellationToken), cancellationToken);
        return ToChargeResult(result);
    }
    #endregion

    #region Reports
    public async Task<IReadOnlyList<PaymentGatewayTransaction>> GetCardTransactionsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, int? status, CancellationToken cancellationToken = default)
    {
        var transactions = await RunAsync(organization, officeId, session => _numberService.QueryCardTransactionsAsync(session, BuildQuery(session.MerchId, startDate, endDate, status), cancellationToken), cancellationToken);
        return transactions.Select(ToTransaction).ToList();
    }

    public async Task<IReadOnlyList<PaymentGatewayTransaction>> GetAchTransactionsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, int? status, CancellationToken cancellationToken = default)
    {
        var transactions = await RunAsync(organization, officeId, session => _numberService.QueryAchTransactionsAsync(session, BuildQuery(session.MerchId, startDate, endDate, status), cancellationToken), cancellationToken);
        return transactions.Select(ToTransaction).ToList();
    }

    public async Task<IReadOnlyList<PaymentGatewayTransaction>> GetAchReturnsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        return await GetAchTransactionsAsync(organization, officeId, startDate, endDate, AchReturnedStatus, cancellationToken);
    }

    public async Task<IReadOnlyList<PaymentGatewaySettlement>> GetSettlementsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, int? status, CancellationToken cancellationToken = default)
    {
        var batches = await RunAsync(organization, officeId, session => _numberService.QueryBatchLogsAsync(session, BuildQuery(session.MerchId, startDate, endDate, status), cancellationToken), cancellationToken);
        return batches.Select(batch => new PaymentGatewaySettlement
        {
            Id = batch.Id,
            BatchNo = batch.BatchNo,
            Amount = batch.Amount,
            Records = batch.Records,
            Code = batch.Code,
            SettleResponse = batch.SettleResponse,
            BatchOpen = batch.BatchOpen,
            BatchClose = batch.BatchClose,
            CreatedOn = batch.CreatedOn,
            FinishedOn = batch.FinishedOn,
            CreatedBy = batch.CreatedBy
        }).ToList();
    }
    #endregion

    #region Number Session
    /// <summary>
    /// Runs a Number call with the office's stored session key. If Number rejects the key (5030 expired,
    /// 5050 IP changed), authenticates once more and retries once. Only once: Number locks the IP after
    /// 6 failed sign-ins in a row.
    /// </summary>
    private async Task<T> RunAsync<T>(Organization organization, int officeId, Func<NumberSession, Task<T>> call, CancellationToken cancellationToken)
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
        // Local development can override it with the sandbox merchant (NumberSettings:MerchId).
        int merchId;
        if (_settings.MerchId is > 0)
        {
            merchId = _settings.MerchId.Value;
        }
        else
        {
            var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(organization.OrganizationId, officeId);
            if (accountingOffice?.MerchId is not > 0)
                throw new InvalidOperationException("The Number Merchant ID is not set up for this office. Please add it in the accounting office's Client Billing Methods.");
            merchId = accountingOffice.MerchId.Value;
        }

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
    #endregion

    #region Number Mapping
    /// <summary>Number's query syntax: A = Merchant ID, B = status code, C = created date.</summary>
    private static string BuildQuery(int merchId, DateOnly startDate, DateOnly endDate, int? status)
    {
        var query = string.Create(CultureInfo.InvariantCulture, $"(A={merchId})&&(C>='{startDate:M/d/yyyy}')&&(C<'{endDate.AddDays(1):M/d/yyyy}')");
        return status is { } code ? $"(B={code})&&{query}" : query;
    }

    private static PaymentGatewayChargeResult ToChargeResult(NumberStoredCardChargeResult result)
    {
        return new PaymentGatewayChargeResult
        {
            Approved = result.Approved,
            FunctionOk = result.FunctionOk,
            TxId = result.TxId,
            TxnCode = result.TxnCode,
            Message = result.Message,
            ErrMsg = result.ErrMsg,
            RespMsg = result.RespMsg,
            ErrCode = result.ErrCode,
            IsPartialApproval = result.IsPartialApproval,
            ApprovedTotal = result.ApprovedTotal,
            AuthorizedAmount = result.AuthorizedAmount,
            AvsResult = result.AvsResult,
            CvvResult = result.CvvResult
        };
    }

    private static PaymentGatewayTransaction ToTransaction(NumberReportTransaction transaction)
    {
        return new PaymentGatewayTransaction
        {
            TxId = transaction.TxId,
            Kind = transaction.Kind,
            TxType = transaction.TxType,
            Status = transaction.Status,
            CreatedOn = transaction.CreatedOn,
            SettledOn = transaction.SettledOn,
            ResolvedOn = transaction.ResolvedOn,
            Amount = transaction.Amount,
            Surcharge = transaction.Surcharge,
            IsPartialApproval = transaction.IsPartialApproval,
            AuthorizedAmount = transaction.AuthorizedAmount,
            AccountHolder = transaction.AccountHolder,
            AccountLast4 = transaction.AccountLast4,
            CardType = transaction.CardType,
            ApprovalCode = transaction.ApprovalCode,
            ConsentId = transaction.ConsentId,
            BatchNo = transaction.BatchNo,
            Origin = transaction.Origin,
            RefId = transaction.RefId,
            ReturnReason = transaction.ReturnReason
        };
    }
    #endregion
}
