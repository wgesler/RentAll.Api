using Microsoft.Extensions.Logging;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;
using System.Globalization;

namespace RentAll.Domain.Managers;

public partial class ReportManager : IReportManager
{
    private readonly IJournalEntryRepository _journalEntryRepository;
    private readonly IAccountingRepository _accountingRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IPropertyRepository _propertyRepository;
    private readonly IAccountingManager _accountingManager;
    private readonly ILogger<ReportManager> _logger;

    public ReportManager(
        IJournalEntryRepository journalEntryRepository,
        IAccountingRepository accountingRepository,
        IOrganizationRepository organizationRepository,
        IPropertyRepository propertyRepository,
        IAccountingManager accountingManager,
        ILogger<ReportManager> logger)
    {
        _journalEntryRepository = journalEntryRepository;
        _accountingRepository = accountingRepository;
        _organizationRepository = organizationRepository;
        _propertyRepository = propertyRepository;
        _accountingManager = accountingManager;
        _logger = logger;
    }

    #region Load
    private async Task<RecapLineSet> LoadRecapLinesAsync(JournalEntryRecapGetCriteria criteria, bool includePaymentInvoiceContext)
    {
        await EnsureRentalIncomeParentAccountIdsAsync(criteria);
        criteria.IncludePaymentInvoiceContext = includePaymentInvoiceContext;
        var allLines = (await _journalEntryRepository.GetJournalEntryRecapLinesAsync(criteria)).ToList();
        return new RecapLineSet
        {
            AllLines = allLines,
            ActivityLines = allLines.Where(line => line.IsInDateRange).ToList()
        };
    }

    private async Task EnsureRentalIncomeParentAccountIdsAsync(JournalEntryRecapGetCriteria criteria)
    {
        if (!string.IsNullOrWhiteSpace(criteria.RentalIncomeParentAccountIds)
            && !string.IsNullOrWhiteSpace(criteria.RentalIncomeParentAccountNos))
            return;

        var parents = await _accountingManager.GetRentalIncomeParentAccountsAsync(
            criteria.OrganizationId,
            criteria.OfficeIds);
        criteria.RentalIncomeParentAccountIds = parents.AccountIds;
        criteria.RentalIncomeParentAccountNos = parents.AccountNos;
    }

    private static string ResolveRentalIncomeParentAccountNoLabel(JournalEntryRecapGetCriteria criteria)
    {
        var accountNos = (criteria.RentalIncomeParentAccountNos ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(accountNo => !string.IsNullOrWhiteSpace(accountNo))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return accountNos.Count == 0 ? string.Empty : accountNos[0];
    }

    private async Task<List<PropertyReportData>> LoadOwnerPropertyReportDataAsync(JournalEntryRecapGetCriteria criteria)
    {
        var properties = (await _propertyRepository.GetPropertyReportDataAsync(criteria.OrganizationId, criteria.OfficeIds, criteria.PropertyId)).ToList();

        return properties
            .Where(property => property.PropertyLeaseType == PropertyLeaseType.PropertyManagement)
            .Where(property => property.PrimaryOwnerId.HasValue && property.PrimaryOwnerId.Value != Guid.Empty)
            .OrderBy(property => property.OfficeName)
            .ThenBy(property => property.PropertyCode)
            .ToList();
    }

    private Dictionary<string, OwnerStartingBalance> BuildOwnerStartingBalanceByProperty(
        JournalEntryRecapGetCriteria criteria,
        IReadOnlyList<int> officeIds,
        IReadOnlyList<JournalEntryLineSearchResult> ownerApLines)
        => BuildOwnerStartingBalanceByPropertyStatic(criteria, officeIds, ownerApLines);

    private static Dictionary<int, DateOnly> ResolveOpeningBalanceSheetCloseDateByOffice(IReadOnlyList<JournalEntryLineSearchResult> ownerApLines)
    {
        return (ownerApLines ?? [])
            .Where(line => line.JournalEntryKindId == (int)JournalEntryKind.OpeningBalanceSheet)
            .GroupBy(line => line.OfficeId)
            .ToDictionary(group => group.Key, group => group.Max(line => line.TransactionDate));
    }

    // Owner cash: OBS ledger, then cycle month-by-month through the report end.
    // Month N starting = month N-1 calculated ending; report starting = balance before report period.
    private static bool IsTrustedOwnerReportPriorMonthAnchor(OwnerReportMonthlyAnchor anchor)
        => anchor.AnchorStatusId == OwnerReportAnchorStatus.Closed
            && !anchor.IsDirty
            && anchor.CalculationVersion == OwnerReportAnchorCalculation.CurrentVersion;

    private (decimal StartingBalance, decimal EndingBalance) ComputeOwnerCashReportMonthBalancesFromObs(
        PropertyReportData property,
        JournalEntryRecapGetCriteria criteria,
        RecapLineSet recapLineSet,
        IReadOnlyList<JournalEntryLineSearchResult> ownerApLines,
        IReadOnlyList<int> officeIds,
        IReadOnlyDictionary<int, DateOnly> openingBalanceSheetCloseByOffice,
        OwnerReportMonthlyAnchor? priorMonthAnchor = null)
    {
        var reportStart = GetReportPeriodStartDate(criteria.StartDate, criteria.EndDate);
        var reportEnd = GetReportPeriodEndDate(criteria.StartDate, criteria.EndDate)
            ?? criteria.EndDate
            ?? criteria.StartDate;

        if (!reportStart.HasValue || !reportEnd.HasValue)
        {
            var ledgerStarting = GetLedgerCashStartingBalance(property, criteria, ownerApLines, officeIds);
            return (ledgerStarting, CalculateCashEndingForPeriodWithStarting(property, criteria, recapLineSet, ledgerStarting));
        }

        if (!openingBalanceSheetCloseByOffice.TryGetValue(property.OfficeId, out var openingBalanceCloseDate))
        {
            var ledgerStarting = GetLedgerCashStartingBalance(property, criteria, ownerApLines, officeIds);
            return (ledgerStarting, CalculateCashEndingForPeriodWithStarting(property, criteria, recapLineSet, ledgerStarting));
        }

        if (reportEnd.Value <= openingBalanceCloseDate)
        {
            var ledgerStarting = GetLedgerCashStartingBalance(property, criteria, ownerApLines, officeIds);
            return (ledgerStarting, CalculateCashEndingForPeriodWithStarting(property, criteria, recapLineSet, ledgerStarting));
        }

        var forwardStartMonth = new DateOnly(openingBalanceCloseDate.Year, openingBalanceCloseDate.Month, 1).AddMonths(1);
        var reportStartMonth = new DateOnly(reportStart.Value.Year, reportStart.Value.Month, 1);
        var reportEndMonth = new DateOnly(reportEnd.Value.Year, reportEnd.Value.Month, 1);
        var expectedPriorPeriodMonth = reportStartMonth.AddMonths(-1);
        var trustedPriorAnchor = priorMonthAnchor is { } anchor
            && IsTrustedOwnerReportPriorMonthAnchor(anchor)
            && anchor.PeriodMonth == expectedPriorPeriodMonth
            ? anchor
            : null;

        var carryingBalance = trustedPriorAnchor?.EndingBalance
            ?? GetLedgerCashStartingBalanceAfterObsClose(
                property,
                openingBalanceCloseDate,
                criteria,
                ownerApLines,
                officeIds);
        var monthLoopStart = trustedPriorAnchor != null ? reportStartMonth : forwardStartMonth;
        var reportStartingBalance = carryingBalance;
        var capturedReportStarting = false;

        for (var monthCursor = monthLoopStart;
             monthCursor <= reportEndMonth;
             monthCursor = monthCursor.AddMonths(1))
        {
            if (!capturedReportStarting && monthCursor >= reportStartMonth)
            {
                reportStartingBalance = carryingBalance;
                capturedReportStarting = true;
            }

            var monthStart = monthCursor == reportStartMonth ? reportStart.Value : monthCursor;
            var monthEnd = monthCursor == reportEndMonth
                ? reportEnd.Value
                : new DateOnly(
                    monthCursor.Year,
                    monthCursor.Month,
                    DateTime.DaysInMonth(monthCursor.Year, monthCursor.Month));
            var monthCriteria = CloneJournalEntryRecapCriteriaWithDates(criteria, monthStart, monthEnd);
            carryingBalance = CalculateCashEndingForPeriodWithStarting(
                property,
                monthCriteria,
                recapLineSet,
                carryingBalance);
        }

        return (reportStartingBalance, carryingBalance);
    }

    private static decimal GetLedgerCashStartingBalanceAfterObsClose(
        PropertyReportData property,
        DateOnly openingBalanceCloseDate,
        JournalEntryRecapGetCriteria criteria,
        IReadOnlyList<JournalEntryLineSearchResult> ownerApLines,
        IReadOnlyList<int> officeIds)
    {
        var firstMonthAfterObs = openingBalanceCloseDate.AddDays(1);
        var obsCriteria = CloneJournalEntryRecapCriteriaWithDates(criteria, firstMonthAfterObs, firstMonthAfterObs);
        return GetLedgerCashStartingBalance(property, obsCriteria, ownerApLines, officeIds);
    }

    private static decimal CalculateCashEndingForPeriodWithStarting(
        PropertyReportData property,
        JournalEntryRecapGetCriteria criteria,
        RecapLineSet recapLineSet,
        decimal startingBalance)
    {
        var activitySourceLines = GetOwnerCashActivitySourceLines(recapLineSet, criteria);
        var propertyActivityLines = FilterOwnerCashActivityLinesByAccountingPeriod(
            BuildOwnerActivityLines(activitySourceLines, recapLineSet.AllLines, OwnerReportActivityMode.Cash),
            criteria);
        var activityLinesByProperty = BuildOwnerActivityLinesByProperty(propertyActivityLines);
        var propertyKey = GetPropertyReportKey(property.OfficeId, property.PropertyId);
        activityLinesByProperty.TryGetValue(propertyKey, out var activityLines);
        activityLines ??= [];

        var receivedIncome = activityLines.Sum(line => line.ReceivedIncome);
        var ownerExpenses = activityLines.Sum(line => line.Expenses);
        var ownerPayment = CalculateCashOwnerPayment(startingBalance, receivedIncome, ownerExpenses, property.WorkingCapitalBalance);
        return CalculateCashEndingBalance(startingBalance, receivedIncome, ownerExpenses, ownerPayment);
    }

    private static JournalEntryRecapGetCriteria CloneOwnerReportBundleLoadCriteria(JournalEntryRecapGetCriteria criteria)
    {
        var reportEndDate = GetReportPeriodEndDate(criteria.StartDate, criteria.EndDate)
            ?? criteria.EndDate
            ?? criteria.StartDate;

        if (!reportEndDate.HasValue)
            return criteria;

        // Null StartDate tells JournalEntryRecap_GetByCriteria to load from go-live per office; OBS JEs are always included.
        return CloneJournalEntryRecapCriteriaWithDates(criteria, null, reportEndDate);
    }

    private static List<JournalEntryRecapLine> FilterRecapLinesToReportMonthActivity(
        IReadOnlyList<JournalEntryRecapLine> recapLines,
        JournalEntryRecapGetCriteria criteria)
    {
        return (recapLines ?? [])
            .Where(line => line.IsInDateRange)
            .Where(line => IsTransactionDateInReportRange(line.TransactionDate, criteria.StartDate, criteria.EndDate))
            .Where(line => IsAccountingPeriodInReportRange(line.AccountingPeriod, criteria.StartDate, criteria.EndDate))
            .ToList();
    }

    private static decimal GetLedgerCashStartingBalance(
        PropertyReportData property,
        JournalEntryRecapGetCriteria criteria,
        IReadOnlyList<JournalEntryLineSearchResult> ownerApLines,
        IReadOnlyList<int> officeIds)
    {
        var startingBalanceByKey = BuildOwnerStartingBalanceByPropertyStatic(criteria, officeIds, ownerApLines);
        var ownerStartingBalance = GetOwnerStartingBalance(startingBalanceByKey, property.OfficeId, property.PropertyId);
        return GetOwnerReportStartingBalance(ownerStartingBalance, cancellableUnpaidIncome: 0m);
    }

    private static Dictionary<string, OwnerStartingBalance> BuildOwnerStartingBalanceByPropertyStatic(
        JournalEntryRecapGetCriteria criteria,
        IReadOnlyList<int> officeIds,
        IReadOnlyList<JournalEntryLineSearchResult> ownerApLines)
    {
        var startingBalanceByKey = new Dictionary<string, OwnerStartingBalance>(StringComparer.OrdinalIgnoreCase);
        var priorMonthClose = GetPriorMonthCloseDate(criteria.StartDate, criteria.EndDate);
        if (!priorMonthClose.HasValue)
            return startingBalanceByKey;

        foreach (var officeId in officeIds)
        {
            var priorMonthOwnerApLines = ownerApLines
                .Where(line => line.OfficeId == officeId && line.TransactionDate <= priorMonthClose.Value);

            foreach (var group in priorMonthOwnerApLines.Where(line => line.PropertyId.HasValue && line.PropertyId.Value != Guid.Empty).GroupBy(line => GetPropertyReportKey(line.OfficeId, line.PropertyId!.Value)))
            {
                startingBalanceByKey[group.Key] = CalculateOwnerStartingBalance(group);
            }
        }

        return startingBalanceByKey;
    }

    #endregion

    #region Build
    private static List<OwnerStatementPropertyActivityLine> BuildOwnerActivityLines(IEnumerable<JournalEntryRecapLine>? activityLines, IEnumerable<JournalEntryRecapLine>? invoiceOwnerIncomeLines, OwnerReportActivityMode mode)
    {
        activityLines ??= [];
        invoiceOwnerIncomeLines ??= [];
        var allLines = activityLines.Concat(invoiceOwnerIncomeLines).ToList();
        var invoiceOwnerIncomeByKey = GetInvoiceOwnerIncomeTotalsByInvoiceKey(invoiceOwnerIncomeLines);
        var prepaymentPaymentSourceIds = GetPrepaymentPaymentSourceIds(allLines);
        var invoiceAccountingPeriodByKey = GetInvoiceAccountingPeriodByInvoiceKey(allLines);
        var rentServiceDatesByJournalEntryCode = GetRentServiceDatesByJournalEntryCode(allLines);
        var groups = new Dictionary<string, OwnerInvoiceActivityGroup>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in activityLines)
        {
            if (!TryGetRecapLinePropertyId(line, out var propertyId))
                continue;

            var category = (line.RecapCategory ?? string.Empty).Trim();
            if (IsManagementFeeLineForOtherReportMode(line, mode))
                continue;

            decimal? grossFeeCharge = null;
            if (IsOwnerActualChargeDebit(line, category))
            {
                category = "Expense";
                grossFeeCharge = line.Debit - line.Credit;
            }

            if (!IsOwnerReportRecapCategory(category))
                continue;

            if (string.Equals(category, "PrePayment", StringComparison.OrdinalIgnoreCase) && line.Amount > 0)
                continue;

            if (IsPrepaymentPaymentRecapLine(line, prepaymentPaymentSourceIds, invoiceAccountingPeriodByKey))
                continue;

            if (string.Equals(category, "Expense", StringComparison.OrdinalIgnoreCase)
                && !IsOwnerPayableExpenseRecapLine(line))
                continue;

            var groupKey = GetOwnerInvoiceActivityGroupKey(line, category);
            if (!groups.TryGetValue(groupKey, out var group))
            {
                var invoiceSourceCode = GetOwnerIncomeInvoiceSourceKey(line, category);
                group = new OwnerInvoiceActivityGroup
                {
                    PropertyId = propertyId,
                    OfficeId = line.OfficeId,
                    InvoiceSourceCode = invoiceSourceCode,
                    AccountingPeriod = line.AccountingPeriod.ToString("yyyy-MM-dd"),
                    SourceDocumentCode = GetRecapSourceDocumentCode(line),
                    TransactionDate = line.TransactionDate.ToString("yyyy-MM-dd"),
                    SortDateValue = line.TransactionDate.ToDateTime(TimeOnly.MinValue).Ticks
                };
                groups[groupKey] = group;
            }

            RollupAmountsForOwnerInvoiceGroup(group, line, category, grossFeeCharge);
            if (AccountingManager.IsOwnerManagementFeeMemo(line.Description) && rentServiceDatesByJournalEntryCode.TryGetValue((line.JournalEntryCode ?? string.Empty).Trim(), out var rentServiceDates))
                group.ManagementFeeServiceDates = rentServiceDates;
            RollupOwnerInvoiceGroupBySourceAndDates(group, line);
        }

        var activityRows = groups.Values
            .Where(IsOwnerInvoiceGroupWithActivity)
            .SelectMany(group => BuildOwnerActivityLinesFromInvoiceGroup(group, GetInvoiceOwnerIncomeKey(group.PropertyId, group.InvoiceSourceCode ?? group.SourceDocumentCode), invoiceOwnerIncomeByKey, mode))
            .ToList();

        if (mode == OwnerReportActivityMode.Accrual)
            activityRows.AddRange(BuildOwnerActivityLinesFromPrepaidReceive(activityLines));

        var ordered = activityRows
            .OrderBy(line => line.OfficeId)
            .ThenBy(line => line.PropertyId);

        if (mode == OwnerReportActivityMode.Cash)
        {
            return ordered
                .ThenBy(line => line.ActivityDate)
                .ThenBy(line => GetOwnerActivityAccountingPeriodSortKey(line.AccountingPeriod))
                .ThenBy(line => GetOwnerActivityLineSortOrder(line))
                .ThenBy(line => line.DocumentCode, StringComparer.Ordinal)
                .ToList();
        }

        return ordered
            .ThenBy(line => GetOwnerActivityAccountingPeriodSortKey(line.AccountingPeriod))
            .ThenBy(line => line.ActivityDate)
            .ThenBy(line => GetOwnerActivityLineSortOrder(line))
            .ThenBy(line => line.DocumentCode, StringComparer.Ordinal)
            .ToList();
    }

    private static Dictionary<string, List<OwnerStatementPropertyActivityLine>> BuildOwnerActivityLinesByProperty(IEnumerable<OwnerStatementPropertyActivityLine> lines)
    {
        return lines
            .GroupBy(line => GetPropertyReportKey(line.OfficeId, line.PropertyId))
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);
    }

    private static IEnumerable<OwnerStatementPropertyActivityLine> BuildOwnerActivityLinesFromPrepaidReceive(IEnumerable<JournalEntryRecapLine>? activityLines)
    {
        foreach (var line in activityLines ?? [])
        {
            if (!TryGetRecapLinePropertyId(line, out var propertyId))
                continue;

            var category = (line.RecapCategory ?? string.Empty).Trim();
            if (!string.Equals(category, "PrePayment", StringComparison.OrdinalIgnoreCase) || line.Amount <= 0)
                continue;

            var sourceDocumentCode = GetRecapSourceDocumentCode(line);
            yield return new OwnerStatementPropertyActivityLine
            {
                PropertyId = propertyId,
                OfficeId = line.OfficeId,
                ActivityId = line.JournalEntryLineId,
                SourceId = line.SourceId,
                JournalEntryLineId = line.JournalEntryLineId,
                JournalEntryKindId = line.JournalEntryKindId,
                ActivityType = GetRecapActivityType(line.SourceTypeId, sourceDocumentCode),
                ActivityDate = line.TransactionDate,
                AccountingPeriod = FormatJournalEntryRecapAccountingPeriod(line.AccountingPeriod.ToString("yyyy-MM-dd")),
                DocumentCode = (line.JournalEntryCode ?? string.Empty).Trim(),
                SourceDocumentCode = sourceDocumentCode,
                Description = StripTenantPaymentMemoForDisplay(line.Description ?? string.Empty),
                PrepaidIncome = line.Amount
            };
        }
    }

    private static IEnumerable<OwnerStatementPropertyActivityLine> BuildOwnerActivityLinesFromInvoiceGroup(OwnerInvoiceActivityGroup group, string invoiceOwnerIncomeKey, IReadOnlyDictionary<string, InvoiceOwnerIncomeTotals> invoiceOwnerIncomeByKey, OwnerReportActivityMode mode)
    {
        invoiceOwnerIncomeByKey.TryGetValue(invoiceOwnerIncomeKey, out var invoiceContext);
        var paidIncome = GetOwnerPaidIncomeForInvoiceGroup(group, invoiceOwnerIncomeKey, invoiceOwnerIncomeByKey);
        var hasOwnerRentInGroup = group.OwnerRentValue != 0;
        var hasPaidIncome = paidIncome != 0;
        var isCrossPeriodPayment = !hasOwnerRentInGroup && hasPaidIncome && invoiceContext?.OwnerRentValue > 0;
        var isAccrual = mode == OwnerReportActivityMode.Accrual;
        var ownerRentAccountingPeriod = FormatJournalEntryRecapAccountingPeriod(group.OwnerRentAccountingPeriod ?? group.AccountingPeriod);
        var ownerRentActualAccountingPeriod = FormatJournalEntryRecapAccountingPeriod(
            !string.IsNullOrWhiteSpace(group.OwnerRentActualAccountingPeriod)
                ? group.OwnerRentActualAccountingPeriod
                : group.AccountingPeriod);
        var paymentAccountingPeriod = ownerRentActualAccountingPeriod;

        if (hasOwnerRentInGroup && hasPaidIncome)
        {
            yield return new OwnerStatementPropertyActivityLine
            {
                PropertyId = group.PropertyId,
                OfficeId = group.OfficeId,
                ActivityId = group.OwnerRentJournalEntryLineId,
                SourceId = group.OwnerRentSourceId,
                JournalEntryLineId = group.OwnerRentJournalEntryLineId,
                ActivityType = GetRecapActivityType(group.OwnerRentSourceTypeId, group.SourceDocumentCode),
                ActivityDate = ParseActivityDate(group.TransactionDate),
                AccountingPeriod = isAccrual ? ownerRentAccountingPeriod : ownerRentActualAccountingPeriod,
                DocumentCode = GetOwnerRentDocumentCode(group),
                SourceDocumentCode = GetOwnerActivityRefNo(group),
                Description = GetOwnerRentActivityDescription(group),
                ExpectedIncome = isAccrual ? group.OwnerRentValue : 0,
                ReceivedIncome = isAccrual ? 0 : paidIncome,
                Expenses = 0,
                OwnerPayment = 0
            };
        }
        else if (hasOwnerRentInGroup)
        {
            yield return new OwnerStatementPropertyActivityLine
            {
                PropertyId = group.PropertyId,
                OfficeId = group.OfficeId,
                ActivityId = group.OwnerRentJournalEntryLineId,
                SourceId = group.OwnerRentSourceId,
                JournalEntryLineId = group.OwnerRentJournalEntryLineId,
                ActivityType = GetRecapActivityType(group.OwnerRentSourceTypeId, group.SourceDocumentCode),
                ActivityDate = ParseActivityDate(group.TransactionDate),
                AccountingPeriod = ownerRentAccountingPeriod,
                DocumentCode = GetOwnerRentDocumentCode(group),
                SourceDocumentCode = GetOwnerActivityRefNo(group),
                Description = GetOwnerRentActivityDescription(group),
                ExpectedIncome = isAccrual ? group.OwnerRentValue : 0,
                ReceivedIncome = 0,
                Expenses = 0,
                OwnerPayment = 0
            };
        }
        else if (hasPaidIncome && !isAccrual)
        {
            yield return new OwnerStatementPropertyActivityLine
            {
                PropertyId = group.PropertyId,
                OfficeId = group.OfficeId,
                ActivityId = isCrossPeriodPayment ? invoiceContext?.OwnerRentJournalEntryLineId ?? group.PaymentJournalEntryLineId : group.PaymentJournalEntryLineId ?? group.OwnerPaymentJournalEntryLineId,
                SourceId = isCrossPeriodPayment ? invoiceContext?.OwnerRentSourceId ?? group.PaymentSourceId : group.PaymentSourceId ?? group.OwnerPaymentSourceId,
                JournalEntryLineId = isCrossPeriodPayment ? invoiceContext?.OwnerRentJournalEntryLineId ?? group.PaymentJournalEntryLineId : group.PaymentJournalEntryLineId ?? group.OwnerPaymentJournalEntryLineId,
                ActivityType = GetRecapActivityType(isCrossPeriodPayment ? invoiceContext?.OwnerRentSourceTypeId ?? group.PaymentSourceTypeId : group.PaymentSourceTypeId ?? group.OwnerPaymentSourceTypeId, group.SourceDocumentCode),
                ActivityDate = ParseActivityDate(group.TransactionDate),
                AccountingPeriod = paymentAccountingPeriod,
                DocumentCode = isCrossPeriodPayment ? GetOwnerRentDocumentCode(group, invoiceContext) : GetTenantPaymentDocumentCode(group),
                SourceDocumentCode = GetOwnerActivityRefNo(group, invoiceContext),
                Description = isCrossPeriodPayment ? GetOwnerRentActivityDescription(group, invoiceContext) : GetTenantPaymentActivityDescription(group),
                ExpectedIncome = 0,
                ReceivedIncome = paidIncome,
                Expenses = 0,
                OwnerPayment = 0
            };
        }

        if (group.OwnerExpenseValue != 0 && !IsOwnerPaymentOwnerExpenseActivity(group))
        {
            yield return new OwnerStatementPropertyActivityLine
            {
                PropertyId = group.PropertyId,
                OfficeId = group.OfficeId,
                ActivityId = group.OwnerExpenseJournalEntryLineId,
                SourceId = group.OwnerExpenseSourceId,
                JournalEntryLineId = group.OwnerExpenseJournalEntryLineId,
                ActivityType = GetRecapActivityType(group.OwnerExpenseSourceTypeId, group.SourceDocumentCode),
                ActivityDate = ParseActivityDate(group.TransactionDate),
                AccountingPeriod = FormatJournalEntryRecapAccountingPeriod(group.AccountingPeriod),
                DocumentCode = GetOwnerExpenseDocumentCode(group),
                SourceDocumentCode = GetOwnerActivityRefNo(group),
                Description = GetOwnerExpenseActivityDescription(group),
                ExpectedIncome = 0,
                ReceivedIncome = 0,
                Expenses = group.OwnerExpenseValue,
                OwnerPayment = 0
            };
        }

        if (group.OwnerPaymentReceivedValue != 0)
        {
            yield return new OwnerStatementPropertyActivityLine
            {
                PropertyId = group.PropertyId,
                OfficeId = group.OfficeId,
                ActivityId = group.OwnerPaymentJournalEntryLineId,
                SourceId = group.OwnerPaymentSourceId,
                JournalEntryLineId = group.OwnerPaymentJournalEntryLineId,
                ActivityType = GetRecapActivityType(group.OwnerPaymentSourceTypeId, group.SourceDocumentCode),
                ActivityDate = ParseActivityDate(group.TransactionDate),
                AccountingPeriod = FormatJournalEntryRecapAccountingPeriod(group.AccountingPeriod),
                DocumentCode = GetOwnerPaymentDocumentCode(group),
                SourceDocumentCode = GetOwnerActivityRefNo(group),
                Description = GetOwnerPaymentActivityDescription(group),
                ExpectedIncome = 0,
                ReceivedIncome = 0,
                Expenses = 0,
                OwnerPayment = group.OwnerPaymentReceivedValue
            };
        }
    }

    #endregion

    #region Rollup

    // Gross Management Fee posts on both Owner Expected and Owner Actual: accrual shows the expected fee, cash shows the actual fee.
    private static bool IsManagementFeeLineForOtherReportMode(JournalEntryRecapLine line, OwnerReportActivityMode mode)
    {
        if (!AccountingManager.IsOwnerManagementFeeMemo(line.Description))
            return false;

        var otherModeKind = mode == OwnerReportActivityMode.Cash ? JournalEntryKind.OwnerExpected : JournalEntryKind.OwnerActual;
        return line.JournalEntryKindId == (int)otherModeKind;
    }

    private static bool IsOwnerActualChargeDebit(JournalEntryRecapLine line, string category)
    {
        return line.JournalEntryKindId == (int)JournalEntryKind.OwnerActual
            && string.Equals(category, "OwnerRentActual", StringComparison.OrdinalIgnoreCase)
            && line.Debit > line.Credit;
    }

    private static void RollupAmountsForOwnerInvoiceGroup(OwnerInvoiceActivityGroup group, JournalEntryRecapLine line, string category, decimal? amountOverride = null)
    {
        var amount = amountOverride ?? line.Amount;
        var memo = (line.Description ?? string.Empty).Trim();
        var journalEntryCode = (line.JournalEntryCode ?? string.Empty).Trim();

        if ((string.Equals(category, "OwnerRent", StringComparison.OrdinalIgnoreCase)
                || string.Equals(category, "OwnerRentActual", StringComparison.OrdinalIgnoreCase))
            && AccountingManager.IsOwnerManagementFeeMemo(memo))
        {
            group.OwnerExpenseValue += -amount;
            if (!string.IsNullOrWhiteSpace(memo))
                group.OwnerExpenseMemo = memo;
            if (!string.IsNullOrWhiteSpace(journalEntryCode))
                group.OwnerExpenseJournalEntryCode = journalEntryCode;
            group.OwnerExpenseJournalEntryLineId = line.JournalEntryLineId;
            group.OwnerExpenseSourceId = line.SourceId;
            group.OwnerExpenseSourceTypeId = line.SourceTypeId;
            return;
        }

        if (string.Equals(category, "OwnerRent", StringComparison.OrdinalIgnoreCase))
        {
            group.OwnerRentValue += amount;
            group.OwnerRentAccountingPeriod = line.AccountingPeriod.ToString("yyyy-MM-dd");
            if (!string.IsNullOrWhiteSpace(memo) && !AccountingManager.IsOwnerGrossPercentFeeMemo(memo))
                group.OwnerRentMemo = memo;
            if (!string.IsNullOrWhiteSpace(journalEntryCode))
                group.OwnerRentJournalEntryCode = journalEntryCode;
            group.OwnerRentJournalEntryLineId = line.JournalEntryLineId;
            group.OwnerRentSourceId = line.SourceId;
            group.OwnerRentSourceTypeId = line.SourceTypeId;
            return;
        }

        if (string.Equals(category, "OwnerRentActual", StringComparison.OrdinalIgnoreCase))
        {
            group.OwnerRentActualValue += amount;
            group.OwnerRentActualAccountingPeriod = line.AccountingPeriod.ToString("yyyy-MM-dd");
            if (line.Credit > line.Debit && !string.IsNullOrWhiteSpace(memo) && !AccountingManager.IsOwnerGrossPercentFeeMemo(memo))
                group.OwnerRentMemo = memo;
            return;
        }

        if (string.Equals(category, "ExpectedIncome", StringComparison.OrdinalIgnoreCase))
        {
            group.ExpectedIncomeValue += amount;
            return;
        }

        if (string.Equals(category, "Payment", StringComparison.OrdinalIgnoreCase) || (string.Equals(category, "PrePayment", StringComparison.OrdinalIgnoreCase) && amount < 0))
        {
            group.PaymentValue += Math.Abs(amount);
            if (!string.IsNullOrWhiteSpace(memo))
                group.PaymentMemo = memo;
            if (!string.IsNullOrWhiteSpace(journalEntryCode))
                group.PaymentJournalEntryCode = journalEntryCode;
            group.PaymentJournalEntryLineId = line.JournalEntryLineId;
            group.PaymentSourceId = line.SourceId;
            group.PaymentSourceTypeId = line.SourceTypeId;
            return;
        }

        if (string.Equals(category, "OwnerPayment", StringComparison.OrdinalIgnoreCase))
        {
            group.OwnerPaymentReceivedValue += amount;
            if (!string.IsNullOrWhiteSpace(memo))
                group.OwnerPaymentMemo = memo;
            if (!string.IsNullOrWhiteSpace(journalEntryCode))
                group.OwnerPaymentJournalEntryCode = journalEntryCode;
            group.OwnerPaymentJournalEntryLineId = line.JournalEntryLineId;
            group.OwnerPaymentSourceId = line.SourceId;
            group.OwnerPaymentSourceTypeId = line.SourceTypeId;
            return;
        }

        if (string.Equals(category, "Expense", StringComparison.OrdinalIgnoreCase))
        {
            group.OwnerExpenseValue += amount;
            if (!string.IsNullOrWhiteSpace(memo))
                group.OwnerExpenseMemo = memo;
            if (!string.IsNullOrWhiteSpace(journalEntryCode))
                group.OwnerExpenseJournalEntryCode = journalEntryCode;
            group.OwnerExpenseJournalEntryLineId = line.JournalEntryLineId;
            group.OwnerExpenseSourceId = line.SourceId;
            group.OwnerExpenseSourceTypeId = line.SourceTypeId;
            return;
        }

        group.OwnerExpenseValue += amount;
        if (!string.IsNullOrWhiteSpace(memo))
            group.OwnerExpenseMemo = memo;
        if (!string.IsNullOrWhiteSpace(journalEntryCode))
            group.OwnerExpenseJournalEntryCode = journalEntryCode;
        group.OwnerExpenseJournalEntryLineId = line.JournalEntryLineId;
        group.OwnerExpenseSourceId = line.SourceId;
        group.OwnerExpenseSourceTypeId = line.SourceTypeId;
    }

    private static void RollupOwnerInvoiceGroupBySourceAndDates(OwnerInvoiceActivityGroup group, JournalEntryRecapLine line)
    {
        var transactionDate = line.TransactionDate.ToString("yyyy-MM-dd");
        if (string.IsNullOrWhiteSpace(transactionDate))
            return;

        if (string.IsNullOrWhiteSpace(group.TransactionDate) || string.CompareOrdinal(transactionDate, group.TransactionDate) < 0)
        {
            group.TransactionDate = transactionDate;
            group.SortDateValue = line.TransactionDate.ToDateTime(TimeOnly.MinValue).Ticks;
        }

        if (string.IsNullOrWhiteSpace(group.SourceDocumentCode))
            group.SourceDocumentCode = GetRecapSourceDocumentCode(line);

        if (!group.SourceId.HasValue && line.SourceId.HasValue)
            group.SourceId = line.SourceId;

        if (!group.SourceTypeId.HasValue && line.SourceTypeId.HasValue)
            group.SourceTypeId = line.SourceTypeId;
    }

    #endregion

    #region Calculate
    private static decimal CalculateUnpaidIncome(decimal invoicedIncome, decimal paidIncome) => Math.Max(0m, invoicedIncome - paidIncome);

    private static OwnerStartingBalance CalculateOwnerStartingBalance(IGrouping<string, JournalEntryLineSearchResult> group)
    {
        return new OwnerStartingBalance
        {
            LedgerBalance = group.Sum(line => line.Credit - line.Debit)
        };
    }

    private static decimal CalculateOwnerReportDrillDownAmount(JournalEntryRecapLine line, string metric, string category)
    {
        var amount = line.Amount;
        if (metric == "outstanding" && string.Equals(category, "OwnerPayment", StringComparison.OrdinalIgnoreCase))
            return -amount;

        if (metric == "balance" && string.Equals(category, "Expense", StringComparison.OrdinalIgnoreCase))
            return -amount;

        return amount;
    }
    #endregion

    #region Get

    private static List<int> GetReportOfficeIds(string officeIdsCsv)
    {
        return officeIdsCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => int.TryParse(value, out var officeId) ? officeId : 0)
            .Where(officeId => officeId > 0)
            .Distinct()
            .ToList();
    }

    private static OwnerStartingBalance GetOwnerStartingBalance(IReadOnlyDictionary<string, OwnerStartingBalance> startingBalanceByKey, int officeId, Guid propertyId)
    {
        if (startingBalanceByKey.TryGetValue(GetPropertyReportKey(officeId, propertyId), out var balance))
        {
            return new OwnerStartingBalance
            {
                OfficeId = officeId,
                PropertyId = propertyId,
                LedgerBalance = balance.LedgerBalance,
                OpeningAccountsPayableAmount = balance.OpeningAccountsPayableAmount,
                OpeningBalanceTransactionDate = balance.OpeningBalanceTransactionDate
            };
        }

        return new OwnerStartingBalance { OfficeId = officeId, PropertyId = propertyId };
    }

    private static decimal GetOwnerReportStartingBalance(OwnerStartingBalance ownerStartingBalance, decimal cancellableUnpaidIncome)
    {
        return ownerStartingBalance.LedgerBalance - cancellableUnpaidIncome;
    }

    private static string GetPropertyReportKey(int officeId, Guid propertyId)
        => $"{officeId}:{propertyId:D}";

    private static DateOnly? GetPriorMonthCloseDate(DateOnly? startDate, DateOnly? endDate)
    {
        if (startDate.HasValue)
            return startDate.Value.AddDays(-1);

        if (endDate.HasValue)
        {
            var firstDayOfMonth = new DateOnly(endDate.Value.Year, endDate.Value.Month, 1);
            return firstDayOfMonth.AddDays(-1);
        }

        return null;
    }

    private static JournalEntryRecapGetCriteria CloneJournalEntryRecapCriteriaWithDates(
        JournalEntryRecapGetCriteria criteria,
        DateOnly? startDate,
        DateOnly? endDate)
    {
        return new JournalEntryRecapGetCriteria
        {
            OrganizationId = criteria.OrganizationId,
            OfficeIds = criteria.OfficeIds,
            PropertyId = criteria.PropertyId,
            ReservationId = criteria.ReservationId,
            StartDate = startDate,
            EndDate = endDate,
            IncludeUnposted = criteria.IncludeUnposted,
            RecapCategory = criteria.RecapCategory,
            IncludePaymentInvoiceContext = criteria.IncludePaymentInvoiceContext,
            IncludeOwnerReportSupplemental = criteria.IncludeOwnerReportSupplemental,
            IncludeEscrowSupplemental = criteria.IncludeEscrowSupplemental,
            RentalIncomeParentAccountIds = criteria.RentalIncomeParentAccountIds,
            RentalIncomeParentAccountNos = criteria.RentalIncomeParentAccountNos
        };
    }

    private static DateOnly? GetReportPeriodStartDate(DateOnly? startDate, DateOnly? endDate)
    {
        if (startDate.HasValue)
            return startDate.Value;

        if (endDate.HasValue)
            return new DateOnly(endDate.Value.Year, endDate.Value.Month, 1);

        return null;
    }

    private static DateOnly? GetReportPeriodEndDate(DateOnly? startDate, DateOnly? endDate)
    {
        if (endDate.HasValue)
            return endDate.Value;

        if (startDate.HasValue)
            return startDate.Value;

        return null;
    }

    private static bool IsAccountingPeriodInReportRange(DateOnly accountingPeriod, DateOnly? startDate, DateOnly? endDate)
    {
        var rangeStart = GetReportPeriodStartDate(startDate, endDate);
        var rangeEnd = GetReportPeriodEndDate(startDate, endDate);
        if (!rangeStart.HasValue && !rangeEnd.HasValue)
            return true;

        var lineMonth = GetCalendarMonthOrdinal(accountingPeriod);
        var startMonth = rangeStart.HasValue ? GetCalendarMonthOrdinal(rangeStart.Value) : (int?)null;
        var endMonth = rangeEnd.HasValue ? GetCalendarMonthOrdinal(rangeEnd.Value) : startMonth;
        if (startMonth.HasValue && lineMonth < startMonth.Value)
            return false;
        if (endMonth.HasValue && lineMonth > endMonth.Value)
            return false;

        return true;
    }

    private static bool IsTransactionDateInReportRange(DateOnly transactionDate, DateOnly? startDate, DateOnly? endDate)
    {
        var rangeStart = GetReportPeriodStartDate(startDate, endDate);
        var rangeEnd = GetReportPeriodEndDate(startDate, endDate);
        if (rangeStart.HasValue && transactionDate < rangeStart.Value)
            return false;
        if (rangeEnd.HasValue && transactionDate > rangeEnd.Value)
            return false;

        return true;
    }

    private static int GetCalendarMonthOrdinal(DateOnly date) => date.Year * 12 + date.Month;

    private static bool IsOwnerCashTransactionDatedRecapCategory(string category) =>
        string.Equals(category, "Payment", StringComparison.OrdinalIgnoreCase)
        || string.Equals(category, "PrePayment", StringComparison.OrdinalIgnoreCase);

    private static bool IsOwnerCashAccountingPeriodFilteredRecapCategory(string category) =>
        string.Equals(category, "OwnerRentActual", StringComparison.OrdinalIgnoreCase)
        || string.Equals(category, "Expense", StringComparison.OrdinalIgnoreCase)
        || string.Equals(category, "OwnerPayment", StringComparison.OrdinalIgnoreCase);

    private static List<JournalEntryRecapLine> GetOwnerCashActivitySourceLines(RecapLineSet recapLineSet, JournalEntryRecapGetCriteria criteria)
    {
        var keyed = new Dictionary<Guid, JournalEntryRecapLine>();

        foreach (var line in recapLineSet.AllLines)
        {
            var category = (line.RecapCategory ?? string.Empty).Trim();
            if (string.Equals(category, "Expense", StringComparison.OrdinalIgnoreCase)
                && line.JournalEntryKindId == (int)JournalEntryKind.OwnerExpected)
                continue;

            if (string.Equals(category, "OwnerRentActual", StringComparison.OrdinalIgnoreCase))
            {
                if (!IsAccountingPeriodInReportRange(line.AccountingPeriod, criteria.StartDate, criteria.EndDate))
                    continue;

                keyed.TryAdd(line.JournalEntryLineId, line);
                continue;
            }

            if (!line.IsInDateRange)
                continue;

            if (IsOwnerCashTransactionDatedRecapCategory(category))
            {
                if (!IsTransactionDateInReportRange(line.TransactionDate, criteria.StartDate, criteria.EndDate))
                    continue;
            }
            else if (IsOwnerCashAccountingPeriodFilteredRecapCategory(category)
                || string.Equals(category, "OwnerRent", StringComparison.OrdinalIgnoreCase))
            {
                if (!IsAccountingPeriodInReportRange(line.AccountingPeriod, criteria.StartDate, criteria.EndDate))
                    continue;
            }
            else if (string.Equals(category, "ExpectedIncome", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            keyed.TryAdd(line.JournalEntryLineId, line);
        }

        return keyed.Values.ToList();
    }

    private static List<OwnerStatementPropertyActivityLine> FilterOwnerCashActivityLinesByAccountingPeriod(
        IEnumerable<OwnerStatementPropertyActivityLine> lines,
        JournalEntryRecapGetCriteria criteria)
    {
        return (lines ?? [])
            .Where(line => IsOwnerStatementActivityLineAccountingPeriodInRange(line.AccountingPeriod, criteria.StartDate, criteria.EndDate))
            .ToList();
    }

    private static bool IsOwnerStatementActivityLineAccountingPeriodInRange(string? accountingPeriod, DateOnly? startDate, DateOnly? endDate)
    {
        if (!TryParseOwnerActivityAccountingPeriod(accountingPeriod, out var parsed))
            return false;

        return IsAccountingPeriodInReportRange(parsed, startDate, endDate);
    }

    private static bool TryParseOwnerActivityAccountingPeriod(string? accountingPeriod, out DateOnly parsed)
    {
        parsed = default;
        var trimmed = (accountingPeriod ?? string.Empty).Trim();
        if (trimmed.Length == 0 || string.Equals(trimmed, "—", StringComparison.Ordinal))
            return false;

        if (DateOnly.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            return true;

        if (DateTime.TryParseExact(trimmed, "MM.yy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var monthYear))
        {
            parsed = DateOnly.FromDateTime(monthYear);
            return true;
        }

        return false;
    }

    // The Management Fee shows the dates of the rent it was taken from: the rent line of the same journal entry.
    private static Dictionary<string, string> GetRentServiceDatesByJournalEntryCode(IEnumerable<JournalEntryRecapLine> lines)
    {
        var datesByCode = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines)
        {
            var category = (line.RecapCategory ?? string.Empty).Trim();
            if (!string.Equals(category, "OwnerRent", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(category, "OwnerRentActual", StringComparison.OrdinalIgnoreCase))
                continue;

            var journalEntryCode = (line.JournalEntryCode ?? string.Empty).Trim();
            var serviceDates = AccountingManager.GetServiceDatesForDisplay(line.Description);
            if (journalEntryCode.Length > 0 && serviceDates.Length > 0)
                datesByCode.TryAdd(journalEntryCode, serviceDates);
        }

        return datesByCode;
    }

    private static Dictionary<string, InvoiceOwnerIncomeTotals> GetInvoiceOwnerIncomeTotalsByInvoiceKey(IEnumerable<JournalEntryRecapLine> lines)
    {
        var totalsByKey = new Dictionary<string, InvoiceOwnerIncomeTotals>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in lines ?? [])
        {
            if (!TryGetRecapLinePropertyId(line, out _))
                continue;

            var category = (line.RecapCategory ?? string.Empty).Trim();
            if (!string.Equals(category, "OwnerRent", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(category, "OwnerRentActual", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(category, "ExpectedIncome", StringComparison.OrdinalIgnoreCase))
                continue;

            if (AccountingManager.IsOwnerManagementFeeMemo(line.Description))
                continue;

            var invoiceKey = GetInvoiceOwnerIncomeKey(line);
            if (!totalsByKey.TryGetValue(invoiceKey, out var totals))
            {
                totals = new InvoiceOwnerIncomeTotals();
                totalsByKey[invoiceKey] = totals;
            }

            if (string.Equals(category, "OwnerRent", StringComparison.OrdinalIgnoreCase))
            {
                totals.OwnerRentValue += line.Amount;
                var memo = (line.Description ?? string.Empty).Trim();
                var journalEntryCode = (line.JournalEntryCode ?? string.Empty).Trim();
                if (!string.IsNullOrWhiteSpace(memo) && !AccountingManager.IsOwnerGrossPercentFeeMemo(memo))
                    totals.OwnerRentMemo = memo;
                if (!string.IsNullOrWhiteSpace(journalEntryCode))
                    totals.OwnerRentJournalEntryCode = journalEntryCode;
                totals.OwnerRentAccountingPeriod = line.AccountingPeriod.ToString("yyyy-MM-dd");
                totals.OwnerRentJournalEntryLineId = line.JournalEntryLineId;
                totals.OwnerRentSourceId = line.SourceId;
                totals.OwnerRentSourceTypeId = line.SourceTypeId;
            }
            else if (string.Equals(category, "OwnerRentActual", StringComparison.OrdinalIgnoreCase))
            {
                totals.OwnerRentActualValue += line.Amount;
                var actualMemo = (line.Description ?? string.Empty).Trim();
                if (line.Credit > line.Debit && !string.IsNullOrWhiteSpace(actualMemo) && !AccountingManager.IsOwnerGrossPercentFeeMemo(actualMemo))
                    totals.OwnerRentMemo = actualMemo;
            }
            else
                totals.ExpectedIncomeValue += line.Amount;
        }

        return totalsByKey;
    }

    private static HashSet<Guid> GetPrepaymentPaymentSourceIds(IEnumerable<JournalEntryRecapLine> lines)
    {
        var sourceIds = new HashSet<Guid>();
        foreach (var line in lines ?? [])
        {
            if (!string.Equals(line.RecapCategory, "PrePayment", StringComparison.OrdinalIgnoreCase) || line.Amount <= 0 || !line.SourceId.HasValue || line.SourceId.Value == Guid.Empty)
                continue;

            sourceIds.Add(line.SourceId.Value);
        }

        return sourceIds;
    }

    private static Dictionary<string, DateOnly> GetInvoiceAccountingPeriodByInvoiceKey(IEnumerable<JournalEntryRecapLine> lines)
    {
        var periodByKey = new Dictionary<string, DateOnly>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in lines ?? [])
        {
            if (!TryGetRecapLinePropertyId(line, out var propertyId))
                continue;

            if (!string.Equals(line.RecapCategory, "OwnerRent", StringComparison.OrdinalIgnoreCase))
                continue;

            var invoiceKey = GetInvoiceOwnerIncomeKey(propertyId, GetRecapSourceDocumentCode(line));
            if (!periodByKey.TryGetValue(invoiceKey, out var existingPeriod) || line.AccountingPeriod < existingPeriod)
                periodByKey[invoiceKey] = line.AccountingPeriod;
        }

        return periodByKey;
    }

    private static string GetOwnerIncomeInvoiceSourceKey(JournalEntryRecapLine line, string category)
    {
        if (string.Equals(category, "Payment", StringComparison.OrdinalIgnoreCase) || (string.Equals(category, "PrePayment", StringComparison.OrdinalIgnoreCase) && line.Amount < 0))
        {
            foreach (var invoiceCode in GetRecapPaymentInvoiceSourceCodes(line))
                return invoiceCode;
        }

        if (string.Equals(category, "OwnerRent", StringComparison.OrdinalIgnoreCase)
            || string.Equals(category, "OwnerRentActual", StringComparison.OrdinalIgnoreCase))
        {
            var fromDescription = AccountingManager.TryParseInvoiceSourceCodeFromMemo(line.Description);
            if (!string.IsNullOrWhiteSpace(fromDescription))
                return fromDescription;
        }

        var sourceDocumentCode = GetRecapSourceDocumentCode(line);
        if (!string.IsNullOrWhiteSpace(sourceDocumentCode))
            return sourceDocumentCode;

        if (line.SourceId.HasValue && line.SourceId.Value != Guid.Empty)
            return line.SourceId.Value.ToString("D");

        return line.JournalEntryLineId.ToString("D");
    }

    private static string GetInvoiceOwnerIncomeKey(JournalEntryRecapLine line)
    {
        if (!TryGetRecapLinePropertyId(line, out var propertyId))
            propertyId = Guid.Empty;

        return GetInvoiceOwnerIncomeKey(propertyId, GetRecapSourceDocumentCode(line));
    }

    private static string GetInvoiceOwnerIncomeKey(Guid propertyId, string sourceDocumentCode)
    {
        var sourceKey = (sourceDocumentCode ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(sourceKey))
            sourceKey = "none";

        return $"{propertyId:D}|{sourceKey}";
    }

    private static string GetOwnerInvoiceActivityGroupKey(JournalEntryRecapLine line, string category)
    {
        if (!TryGetRecapLinePropertyId(line, out var propertyId))
            propertyId = Guid.Empty;

        var periodKey = line.AccountingPeriod.ToString("yyyy-MM-dd");
        if (string.Equals(category, "Expense", StringComparison.OrdinalIgnoreCase))
            return $"{propertyId:D}|{periodKey}|expense|{line.JournalEntryLineId:D}";

        if (string.Equals(category, "OwnerPayment", StringComparison.OrdinalIgnoreCase))
            return $"{propertyId:D}|{periodKey}|ownerpayment|{line.JournalEntryLineId:D}";

        var invoiceSourceKey = GetOwnerIncomeInvoiceSourceKey(line, category);
        return $"{propertyId:D}|income|{invoiceSourceKey}";
    }

    private static decimal GetOwnerPaidIncomeForInvoiceGroup(OwnerInvoiceActivityGroup group, string invoiceOwnerIncomeKey, IReadOnlyDictionary<string, InvoiceOwnerIncomeTotals> invoiceOwnerIncomeByKey)
    {
        _ = invoiceOwnerIncomeKey;
        _ = invoiceOwnerIncomeByKey;
        return group.OwnerRentActualValue;
    }

    private static int GetOwnerActivityLineSortOrder(OwnerStatementPropertyActivityLine line)
    {
        if (line.Expenses != 0 && line.ExpectedIncome == 0 && line.ReceivedIncome == 0 && line.PrepaidIncome == 0)
            return 3;
        if (line.ExpectedIncome > line.ReceivedIncome)
            return 0;
        if (line.PrepaidIncome != 0 && line.ExpectedIncome == 0 && line.ReceivedIncome == 0)
            return 2;
        if (line.ExpectedIncome == 0 && line.ReceivedIncome != 0)
            return 2;
        return 1;
    }

    private static string GetOwnerActivityAccountingPeriodSortKey(string? accountingPeriod)
    {
        if (string.IsNullOrWhiteSpace(accountingPeriod))
            return string.Empty;

        var trimmed = accountingPeriod.Trim();
        if (DateOnly.TryParseExact(trimmed, "MM.yy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var monthYearPeriod))
            return monthYearPeriod.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        if (DateOnly.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedPeriod))
            return parsedPeriod.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return trimmed;
    }

    private static string GetOwnerActivityRefNo(OwnerInvoiceActivityGroup group, InvoiceOwnerIncomeTotals? invoiceContext = null)
    {
        var refNo = (group.SourceDocumentCode ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(refNo))
            return refNo;

        return (group.InvoiceSourceCode ?? string.Empty).Trim();
    }

    private static string GetOwnerRentDocumentCode(OwnerInvoiceActivityGroup group, InvoiceOwnerIncomeTotals? invoiceContext = null)
    {
        var ownerRentJournalEntryCode = (group.OwnerRentJournalEntryCode ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(ownerRentJournalEntryCode))
            ownerRentJournalEntryCode = (invoiceContext?.OwnerRentJournalEntryCode ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(ownerRentJournalEntryCode))
            return ownerRentJournalEntryCode;

        return (group.SourceDocumentCode ?? string.Empty).Trim();
    }

    private static string GetOwnerRentActivityDescription(OwnerInvoiceActivityGroup group, InvoiceOwnerIncomeTotals? invoiceContext = null)
    {
        var memo = (group.OwnerRentMemo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(memo))
            memo = (invoiceContext?.OwnerRentMemo ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(memo))
            return StripOwnerMemoPrefixForDisplay(memo);

        return GetOwnerRentDocumentCode(group, invoiceContext);
    }

    private static string GetOwnerExpenseDocumentCode(OwnerInvoiceActivityGroup group)
    {
        var ownerExpenseJournalEntryCode = (group.OwnerExpenseJournalEntryCode ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(ownerExpenseJournalEntryCode))
            return ownerExpenseJournalEntryCode;

        return (group.SourceDocumentCode ?? string.Empty).Trim();
    }

    private static string GetOwnerExpenseActivityDescription(OwnerInvoiceActivityGroup group)
    {
        var memo = (group.OwnerExpenseMemo ?? string.Empty).Trim();
        if (AccountingManager.IsOwnerManagementFeeMemo(memo))
            return $"{StripOwnerMemoPrefixForDisplay(memo)} {group.ManagementFeeServiceDates}".Trim();
        if (!string.IsNullOrWhiteSpace(memo))
            return StripOwnerMemoPrefixForDisplay(memo);

        return GetOwnerExpenseDocumentCode(group);
    }

    private static string GetOwnerPaymentDocumentCode(OwnerInvoiceActivityGroup group)
    {
        var ownerPaymentJournalEntryCode = (group.OwnerPaymentJournalEntryCode ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(ownerPaymentJournalEntryCode))
            return ownerPaymentJournalEntryCode;

        return (group.SourceDocumentCode ?? string.Empty).Trim();
    }

    private static string GetOwnerPaymentActivityDescription(OwnerInvoiceActivityGroup group)
    {
        var memo = (group.OwnerPaymentMemo ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(memo))
            return StripOwnerMemoPrefixForDisplay(memo);

        return GetOwnerPaymentDocumentCode(group);
    }

    private static string GetTenantPaymentDocumentCode(OwnerInvoiceActivityGroup group)
    {
        var paymentJournalEntryCode = (group.PaymentJournalEntryCode ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(paymentJournalEntryCode))
            return paymentJournalEntryCode;

        var ownerPaymentJournalEntryCode = (group.OwnerPaymentJournalEntryCode ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(ownerPaymentJournalEntryCode))
            return ownerPaymentJournalEntryCode;

        return (group.SourceDocumentCode ?? string.Empty).Trim();
    }

    private static string GetTenantPaymentActivityDescription(OwnerInvoiceActivityGroup group)
    {
        var memo = (group.PaymentMemo ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(memo))
            return StripTenantPaymentMemoForDisplay(memo);

        memo = (group.OwnerPaymentMemo ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(memo))
            return StripOwnerMemoPrefixForDisplay(memo);

        // Gross Owner Actual rent (no tenant payment line in the group): show the rent memo, stopped at the rent dates.
        memo = (group.OwnerRentMemo ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(memo))
            return StripOwnerMemoPrefixForDisplay(memo);

        return GetTenantPaymentDocumentCode(group);
    }

    #endregion

    #region Helpers

    private static bool IsOwnerPayableExpenseRecapLine(JournalEntryRecapLine line)
    {
        return line.DefaultOwnActPayableAccountId is > 0
            && line.ChartOfAccountId == line.DefaultOwnActPayableAccountId.Value;
    }

    private static bool IsOwnerPaymentOwnerExpenseActivity(OwnerInvoiceActivityGroup group)
    {
        if (group.OwnerExpenseSourceTypeId == (int)SourceType.OwnerDistribution)
            return true;

        if (AccountingManager.IsOwnerPaymentRecapMemo(group.OwnerExpenseMemo))
            return true;

        return AccountingManager.IsLegacyOwnerStatementPaymentMemo(group.OwnerExpenseMemo);
    }

    private static bool IsOwnerReportRecapCategory(string category) =>
        string.Equals(category, "OwnerRent", StringComparison.OrdinalIgnoreCase)
        || string.Equals(category, "OwnerRentActual", StringComparison.OrdinalIgnoreCase)
        || string.Equals(category, "OwnerPayment", StringComparison.OrdinalIgnoreCase)
        || string.Equals(category, "ExpectedIncome", StringComparison.OrdinalIgnoreCase)
        || string.Equals(category, "Payment", StringComparison.OrdinalIgnoreCase)
        || string.Equals(category, "PrePayment", StringComparison.OrdinalIgnoreCase)
        || string.Equals(category, "Expense", StringComparison.OrdinalIgnoreCase);

    private static bool IsOwnerInvoiceGroupWithActivity(OwnerInvoiceActivityGroup group) =>
        group.OwnerRentValue != 0 || group.OwnerRentActualValue != 0 || group.OwnerExpenseValue != 0 || group.OwnerPaymentReceivedValue != 0 || group.PaymentValue != 0;

    private static bool IsPrepaymentPaymentRecapLine(JournalEntryRecapLine line, IReadOnlySet<Guid> prepaymentPaymentSourceIds, IReadOnlyDictionary<string, DateOnly> invoiceAccountingPeriodByKey)
    {
        if (!string.Equals(line.RecapCategory, "Payment", StringComparison.OrdinalIgnoreCase))
            return false;

        if (line.SourceId.HasValue && line.SourceId.Value != Guid.Empty && prepaymentPaymentSourceIds.Contains(line.SourceId.Value))
            return true;

        if (!TryGetRecapLinePropertyId(line, out var propertyId))
            return false;

        var invoiceSourceCode = GetOwnerIncomeInvoiceSourceKey(line, "Payment");
        if (string.IsNullOrWhiteSpace(invoiceSourceCode))
            return false;

        var invoiceKey = GetInvoiceOwnerIncomeKey(propertyId, invoiceSourceCode);
        if (!invoiceAccountingPeriodByKey.TryGetValue(invoiceKey, out var invoiceAccountingPeriod))
            return false;

        return line.TransactionDate < invoiceAccountingPeriod;
    }

    private static bool TryGetRecapLinePropertyId(JournalEntryRecapLine line, out Guid propertyId)
    {
        if (line.PropertyId.HasValue && line.PropertyId.Value != Guid.Empty)
        {
            propertyId = line.PropertyId.Value;
            return true;
        }

        propertyId = Guid.Empty;
        return false;
    }

    private static string StripTenantPaymentMemoForDisplay(string memo) => AccountingManager.StripTenantPaymentMemoForDisplay(memo);

    private static string StripOwnerMemoPrefixForDisplay(string memo) => AccountingManager.StripOwnerMemoPrefixForDisplay(memo);

    private static DateOnly ParseActivityDate(string transactionDate)
    {
        if (DateOnly.TryParse(transactionDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return parsed;

        return default;
    }

    #endregion

    #region Drilldown

    public async Task<IEnumerable<OwnerStatementJournalEntryLine>> GetOwnerReportJournalEntryLinesAsync(OwnerReportJournalEntryDrillDownCriteria criteria)
    {
        var officeIds = GetReportOfficeIds(criteria.OfficeIds);
        if (officeIds.Count == 0 || criteria.OwnerId == Guid.Empty)
            return Enumerable.Empty<OwnerStatementJournalEntryLine>();

        var recapCriteria = new JournalEntryRecapGetCriteria
        {
            OrganizationId = criteria.OrganizationId,
            OfficeIds = criteria.OfficeIds,
            PropertyId = criteria.PropertyId,
            StartDate = criteria.StartDate,
            EndDate = criteria.EndDate
        };
        await EnsureRentalIncomeParentAccountIdsAsync(recapCriteria);

        var properties = await LoadOwnerPropertyReportDataAsync(recapCriteria);
        var propertyIdsForOwner = properties
            .Where(property => property.PrimaryOwnerId == criteria.OwnerId)
            .Where(property => !criteria.PropertyId.HasValue || property.PropertyId == criteria.PropertyId.Value)
            .Select(property => property.PropertyId)
            .ToHashSet();

        if (propertyIdsForOwner.Count == 0)
            return Enumerable.Empty<OwnerStatementJournalEntryLine>();

        var recapLines = (await _journalEntryRepository.GetJournalEntryRecapLinesAsync(recapCriteria))
            .Where(line => line.PropertyId.HasValue && propertyIdsForOwner.Contains(line.PropertyId.Value))
            .Where(line => line.Amount != 0)
            .ToList();

        var metric = (criteria.Metric ?? string.Empty).Trim().ToLowerInvariant();
        return recapLines
            .Where(line => MatchesOwnerReportDrillDownMetric(line, metric))
            .Select(line => BuildOwnerReportJournalEntryLine(line, metric))
            .OrderByDescending(line => line.TransactionDate)
            .ThenByDescending(line => line.JournalEntryCode)
            .ThenByDescending(line => line.Amount)
            .ToList();
    }

    private static bool MatchesOwnerReportDrillDownMetric(JournalEntryRecapLine line, string metric)
    {
        var category = (line.RecapCategory ?? string.Empty).Trim();

        return metric switch
        {
            "expected" => string.Equals(category, "OwnerRent", StringComparison.OrdinalIgnoreCase),
            "prepaid" => string.Equals(category, "PrePayment", StringComparison.OrdinalIgnoreCase),
            "paidincome" => string.Equals(category, "OwnerPayment", StringComparison.OrdinalIgnoreCase),
            "outstanding" => string.Equals(category, "OwnerRent", StringComparison.OrdinalIgnoreCase)
                || string.Equals(category, "OwnerPayment", StringComparison.OrdinalIgnoreCase),
            "income" => string.Equals(category, "OwnerRent", StringComparison.OrdinalIgnoreCase),
            "expenses" => string.Equals(category, "Expense", StringComparison.OrdinalIgnoreCase),
            "balance" => string.Equals(category, "OwnerRent", StringComparison.OrdinalIgnoreCase)
                || string.Equals(category, "Expense", StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    private static OwnerStatementJournalEntryLine BuildOwnerReportJournalEntryLine(JournalEntryRecapLine line, string metric)
    {
        var category = MapRecapCategoryToDrillDownCategory(line.RecapCategory);
        return new OwnerStatementJournalEntryLine
        {
            JournalEntryLineId = line.JournalEntryLineId,
            JournalEntryId = line.JournalEntryId,
            JournalEntryCode = line.JournalEntryCode,
            TransactionDate = line.TransactionDate,
            OfficeId = line.OfficeId,
            PropertyId = line.PropertyId ?? Guid.Empty,
            PropertyCode = (line.PropertyCode ?? string.Empty).Trim(),
            ChartOfAccountId = line.ChartOfAccountId,
            AccountNo = line.AccountNo,
            ChartOfAccountName = line.ChartOfAccountName,
            Description = line.Description,
            Debit = line.Debit,
            Credit = line.Credit,
            Category = category,
            Amount = CalculateOwnerReportDrillDownAmount(line, metric, category)
        };
    }

    private static string MapRecapCategoryToDrillDownCategory(string? recapCategory)
    {
        return (recapCategory ?? string.Empty).Trim() switch
        {
            "ExpectedIncome" => "Expected",
            "PrePayment" => "PrePaid",
            "Payment" => "PaidIncome",
            "OwnerRent" => "Actual",
            "OwnerPayment" => "OwnerPayment",
            "Expense" => "Expense",
            _ => (recapCategory ?? string.Empty).Trim()
        };
    }

    #endregion
}
