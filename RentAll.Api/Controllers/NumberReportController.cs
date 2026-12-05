using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Reports.Number;
using RentAll.Api.Services;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models.Accounting;

namespace RentAll.Api.Controllers;

/// <summary>
/// Accounting > Reports > Number: what Number (EasyPay) processed for an office, read live from Number's Query endpoints.
/// Only for offices whose payment integration is Number.
/// </summary>
[ApiController]
[Route("api/report/number")]
[Authorize]
public class NumberReportController : BaseController
{
    // Number's transaction status code for ACH returns (B=4).
    private const int ReturnedStatus = 4;

    private readonly IOrganizationRepository _organizationRepository;
    private readonly IAccountingRepository _accountingRepository;
    private readonly INumberService _numberService;
    private readonly NumberSessionStore _numberSessionStore;
    private readonly ILogger<NumberReportController> _logger;

    public NumberReportController(IOrganizationRepository organizationRepository, IAccountingRepository accountingRepository, INumberService numberService, NumberSessionStore numberSessionStore, ILogger<NumberReportController> logger)
    {
        _organizationRepository = organizationRepository;
        _accountingRepository = accountingRepository;
        _numberService = numberService;
        _numberSessionStore = numberSessionStore;
        _logger = logger;
    }

    /// <summary>Every card and ACH transaction in the range, matched to the RentAll payment recorded for it.</summary>
    [HttpPost("transactions")]
    public async Task<IActionResult> GetTransactions([FromBody] GetNumberReportDto dto, CancellationToken cancellationToken)
    {
        return await RunReportAsync(dto, "Number transactions", async (organization, session) =>
        {
            var status = dto.Status == -1 ? (int?)null : dto.Status;
            var transactions = new List<NumberReportTransaction>();
            if (dto.IncludesCard)
                transactions.AddRange(await _numberService.QueryCardTransactionsAsync(session, dto.ToNumberQuery(session.MerchId, status), cancellationToken));
            if (dto.IncludesAch)
                transactions.AddRange(await _numberService.QueryAchTransactionsAsync(session, dto.ToNumberQuery(session.MerchId, status), cancellationToken));
            return await ToRowsAsync(dto.OfficeId, transactions);
        }, cancellationToken);
    }

    /// <summary>ACH debits the bank returned (Number status Returned), created in the range, with the RentAll payment to reverse.</summary>
    [HttpPost("ach-returns")]
    public async Task<IActionResult> GetAchReturns([FromBody] GetNumberReportDto dto, CancellationToken cancellationToken)
    {
        return await RunReportAsync(dto, "Number ACH returns", async (organization, session) =>
        {
            var transactions = await _numberService.QueryAchTransactionsAsync(session, dto.ToNumberQuery(session.MerchId, ReturnedStatus), cancellationToken);
            return await ToRowsAsync(dto.OfficeId, transactions);
        }, cancellationToken);
    }

    /// <summary>Number's settlement batches created in the range; Status: -1 all, 1 failed, 2 approved (Number's batch status codes).</summary>
    [HttpPost("settlements")]
    public async Task<IActionResult> GetSettlements([FromBody] GetNumberReportDto dto, CancellationToken cancellationToken)
    {
        return await RunReportAsync(dto, "Number settlements", async (organization, session) =>
        {
            if (dto.Status is not (-1 or 1 or 2))
                throw new InvalidOperationException("Settlement status must be All, Approved or Failed");
            var status = dto.Status == -1 ? (int?)null : dto.Status;
            var batches = await _numberService.QueryBatchLogsAsync(session, dto.ToNumberQuery(session.MerchId, status), cancellationToken);
            return batches.OrderByDescending(batch => batch.CreatedOn).Select(batch => new NumberSettlementReportRowDto(batch)).ToList();
        }, cancellationToken);
    }

    /// <summary>Checks the request, the office access and that the office uses Number, then runs the Number calls.</summary>
    private async Task<IActionResult> RunReportAsync<T>(GetNumberReportDto? dto, string reportName, Func<Organization, NumberSession, Task<T>> run, CancellationToken cancellationToken)
    {
        if (dto == null)
            return BadRequest($"{reportName} search criteria is required");
        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");
        if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.TryParse(id, out var officeId) && officeId == dto.OfficeId))
            return Unauthorized("You do not have access to this office");

        try
        {
            var organization = await _organizationRepository.GetOrganizationByIdAsync(CurrentOrganizationId);
            if (organization == null)
                return NotFound("Organization not found");
            var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(CurrentOrganizationId, dto.OfficeId);
            if (accountingOffice?.PaymentIntegrationTypeId != (int)PaymentIntegrationType.Number)
                return BadRequest("This office does not use Number");

            var report = await _numberSessionStore.RunAsync(organization, dto.OfficeId, session => run(organization, session), cancellationToken);
            return Ok(report);
        }
        catch (InvalidOperationException ex)
        {
            // Number's own answer (not set up, not reachable, query rejected): show it as is.
            _logger.LogWarning(ex, "{Report} failed for office {OfficeId}", reportName, dto.OfficeId);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return ServerErrorFromException(ex, reportName, $"An error occurred while retrieving the {reportName.ToLowerInvariant()} report", dto.OfficeId);
        }
    }

    /// <summary>Newest first, each with the RentAll payment recorded for its Number transaction ID.</summary>
    private async Task<List<NumberTransactionReportRowDto>> ToRowsAsync(int officeId, IReadOnlyList<NumberReportTransaction> transactions)
    {
        var payments = await _accountingRepository.GetPaymentsByNumberTxIdsAsync(CurrentOrganizationId, officeId, transactions.Select(transaction => transaction.TxId));
        var paymentsByTxId = payments.GroupBy(payment => (long)payment.NumberTxId).ToDictionary(group => group.Key, group => group.OrderByDescending(payment => payment.IsActive).First());
        return transactions
            .OrderByDescending(transaction => transaction.CreatedOn)
            .Select(transaction => new NumberTransactionReportRowDto(transaction, paymentsByTxId.GetValueOrDefault(transaction.TxId)))
            .ToList();
    }
}
