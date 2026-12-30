using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Models;
using System.Globalization;
using System.Text.RegularExpressions;

namespace RentAll.Domain.Managers;

public partial class AccountingManager
{
    private sealed class CrossPeriodInvoiceAccountingContext
    {
        public required IReadOnlyList<ChartOfAccount> ChartOfAccounts { get; init; }
        public required AccountingOffice? AccountingOffice { get; init; }
        public required IReadOnlyDictionary<int, CostCode> CostCodeById { get; init; }
        public required Office? Office { get; init; }
    }

    #region Cross-Period Invoice Journal Entries
    private async Task<(JournalEntry? Entry, string? DecisionMessage, bool PostAsStandardInvoice)> CreateJournalEntriesFromCrossPeriodInvoiceAsync(Invoice invoice, Guid currentUser)
    {
        if (InvoiceCrossesMoreThanTwoAccountingMonths(invoice))
            return await CreateJournalEntriesFromMultiMonthCrossPeriodInvoiceAsync(invoice, currentUser);

        if (!TryCreateCrossPeriodInvoiceSlices(invoice, out var firstPeriodInvoice, out var secondPeriodInvoice))
            return (null, "Could not resolve cross-period date ranges from the rental fee ledger line.", false);

        var reservation = await _reservationRepository.GetReservationByIdAsync(invoice.ReservationId!.Value, invoice.OrganizationId);
        if (reservation == null)
            return (null, $"Reservation {invoice.ReservationId} was not found; cannot regenerate cross-period ledger lines.", false);

        if (!await TryPopulateCrossPeriodInvoiceLedgerLinesAsync(firstPeriodInvoice, reservation))
            return (null, $"Could not regenerate ledger lines for the first accounting period ({firstPeriodInvoice.AccountingPeriod:MM'/'yyyy}).", false);

        if (!await TryPopulateCrossPeriodInvoiceLedgerLinesAsync(secondPeriodInvoice, reservation))
            return (null, $"Could not regenerate ledger lines for the second accounting period ({secondPeriodInvoice.AccountingPeriod:MM'/'yyyy}).", false);

        if (TryGetNaFrequencyExtraFee(invoice, reservation, out var naFeeDescription))
            return (null, $"Extra fee '{naFeeDescription}' has an unsupported (NA) frequency; cannot determine how to split it across accounting periods.", false);

        var accountingContext = await LoadCrossPeriodInvoiceAccountingContextAsync(invoice);

        var apportionableIncomeLines = await GetApportionableIncomeChargeLinesAsync(invoice, reservation, accountingContext);
        if (!TryApplyApportionedCrossPeriodLinesFromOriginal(invoice, firstPeriodInvoice, secondPeriodInvoice, reservation, apportionableIncomeLines, accountingContext.CostCodeById, accountingContext.Office?.DepartureFeeCcId))
            return (null, "Could not apportion the invoice charges across the two accounting periods.", false);

        var originalChargeTotal = SumInvoiceChargeLines(invoice, accountingContext.CostCodeById);
        var splitChargeTotal = SumInvoiceChargeLines(firstPeriodInvoice, accountingContext.CostCodeById)
            + SumInvoiceChargeLines(secondPeriodInvoice, accountingContext.CostCodeById);

        if (originalChargeTotal != splitChargeTotal)
        {
            var breakdown = BuildCrossPeriodChargeBreakdown(invoice, firstPeriodInvoice, secondPeriodInvoice, accountingContext.CostCodeById);
            return (null, $"Split charge total ({splitChargeTotal:0.00}) does not match the original invoice charge total ({originalChargeTotal:0.00}). {breakdown}", false);
        }

        var firstSliceChargeTotal = SumInvoiceChargeLines(firstPeriodInvoice, accountingContext.CostCodeById);
        var secondSliceChargeTotal = SumInvoiceChargeLines(secondPeriodInvoice, accountingContext.CostCodeById);
        if (firstSliceChargeTotal == 0 || secondSliceChargeTotal == 0)
        {
            // Every charge actually falls in a single accounting period (e.g. a nightly rental whose
            // checkout day is the 1st of the next month has 0 billable nights in that month). This is not
            // a real cross-period invoice; signal the caller to post it as one standard journal entry.
            return (null, "Both period slices have zero charges on at least one side; posting as a single journal entry.", true);
        }

        var chartOfAccounts = accountingContext.ChartOfAccounts.ToList();
        var allInvoiceEntries = await GetAllJournalEntriesForInvoiceAsync(
            invoice.OrganizationId,
            invoice.OfficeId,
            invoice.InvoiceId);
        var firstExistingEntries = FilterInvoiceJournalEntriesForAccountingPeriod(
            allInvoiceEntries,
            firstPeriodInvoice.AccountingPeriod);
        var secondExistingEntries = FilterInvoiceJournalEntriesForAccountingPeriod(
            allInvoiceEntries,
            secondPeriodInvoice.AccountingPeriod);

        var firstEntry = await UpsertCrossPeriodSliceJournalEntryAsync(
            firstPeriodInvoice,
            invoice.InvoiceId,
            chartOfAccounts,
            accountingContext.AccountingOffice,
            firstExistingEntries,
            currentUser);

        var secondEntry = await UpsertCrossPeriodSliceJournalEntryAsync(
            secondPeriodInvoice,
            invoice.InvoiceId,
            chartOfAccounts,
            accountingContext.AccountingOffice,
            secondExistingEntries,
            currentUser);

        var retainedEntryIds = new HashSet<Guid>();
        if (firstEntry != null)
            retainedEntryIds.Add(firstEntry.JournalEntryId);
        if (secondEntry != null)
            retainedEntryIds.Add(secondEntry.JournalEntryId);

        var referenceYear = invoice.AccountingPeriod != default
            ? invoice.AccountingPeriod.Year
            : invoice.InvoiceDate.Year;

        if (invoice.LedgerLines.Any(l => l.Amount != 0 && IsCrossMonthRentalLine(l, referenceYear)))
        {
            if (TryGetInvoiceRentalLineAmount(firstPeriodInvoice, out _))
            {
                var firstRentPlus4000Base = await GetInvoiceRentPlus4000BaseAsync(firstPeriodInvoice);
                var firstOwnerShare = await UpsertJournalEntryFromInvoiceForOwnerShareAsync(
                    firstPeriodInvoice,
                    firstRentPlus4000Base,
                    firstExistingEntries,
                    currentUser);
                if (firstOwnerShare != null)
                    retainedEntryIds.Add(firstOwnerShare.JournalEntryId);
            }

            if (TryGetInvoiceRentalLineAmount(secondPeriodInvoice, out _))
            {
                var secondRentPlus4000Base = await GetInvoiceRentPlus4000BaseAsync(secondPeriodInvoice);
                var secondOwnerShare = await UpsertJournalEntryFromInvoiceForOwnerShareAsync(
                    secondPeriodInvoice,
                    secondRentPlus4000Base,
                    secondExistingEntries,
                    currentUser);
                if (secondOwnerShare != null)
                    retainedEntryIds.Add(secondOwnerShare.JournalEntryId);
            }
        }

        await DeleteJournalEntriesExceptAsync(
            firstExistingEntries.Where(IsInvoiceChargeOrOwnerExpectedJournalEntry),
            retainedEntryIds,
            invoice.OrganizationId,
            currentUser);
        await DeleteJournalEntriesExceptAsync(
            secondExistingEntries.Where(IsInvoiceChargeOrOwnerExpectedJournalEntry),
            retainedEntryIds,
            invoice.OrganizationId,
            currentUser);

        await LogInvoiceSplitDecisionAsync(invoice, split: true, firstPeriodInvoice, secondPeriodInvoice, message: "Cross-period split applied.");

        return (firstEntry, null, false);
    }

    private async Task<CrossPeriodInvoiceAccountingContext> LoadCrossPeriodInvoiceAccountingContextAsync(Invoice invoice)
    {
        var accountContextTask = LoadAccountContextAsync(invoice.OrganizationId, invoice.OfficeId);
        var costCodesTask = LoadCostCodeByOfficeIdAsync(invoice.OrganizationId, invoice.OfficeId);
        var officeContextTask = LoadOfficeCostCodeContextAsync(invoice.OrganizationId, invoice.OfficeId);
        await Task.WhenAll(accountContextTask, costCodesTask, officeContextTask);

        var (chartOfAccounts, accountingOffice) = await accountContextTask;
        var costCodeById = await costCodesTask;
        var (office, _) = await officeContextTask;

        return new CrossPeriodInvoiceAccountingContext
        {
            ChartOfAccounts = chartOfAccounts,
            AccountingOffice = accountingOffice,
            CostCodeById = costCodeById,
            Office = office
        };
    }

    private async Task<JournalEntry?> UpsertCrossPeriodSliceJournalEntryAsync(Invoice sliceInvoice, Guid sourceId, List<ChartOfAccount> chartOfAccounts, AccountingOffice? accountingOffice, IReadOnlyList<JournalEntry> existingSliceEntries, Guid currentUser)
    {
        var journalEntry = await CreateJournalEntryFromInvoiceAsync(
            sliceInvoice,
            chartOfAccounts,
            accountingOffice,
            currentUser,
            sourceId);
        var accountsReceivableAccountId = GetDefaultAccountsReceivable(chartOfAccounts, sliceInvoice.OfficeId, accountingOffice);
        var chargeExisting = existingSliceEntries.FirstOrDefault(entry =>
            IsInvoiceChargeJournalEntry(entry, accountsReceivableAccountId)
            && MatchesJournalEntryAccountingPeriod(entry, sliceInvoice.AccountingPeriod));
        return await UpsertAutoGeneratedJournalEntryAsync(
            journalEntry,
            chargeExisting != null ? [chargeExisting] : [],
            currentUser,
            sliceInvoice.OrganizationId);
    }

    private async Task<(Invoice FirstSlice, Invoice SecondSlice)?> TryBuildCrossPeriodApportionedSlicesAsync(Invoice invoice)
    {
        if (!InvoiceCrossesAccountingPeriodBoundary(invoice))
            return null;

        if (!invoice.ReservationId.HasValue || invoice.ReservationId == Guid.Empty)
            return null;

        if (!TryCreateCrossPeriodInvoiceSlices(invoice, out var firstPeriodInvoice, out var secondPeriodInvoice))
            return null;

        var reservation = await _reservationRepository.GetReservationByIdAsync(invoice.ReservationId.Value, invoice.OrganizationId);
        if (reservation == null)
            return null;

        if (TryGetNaFrequencyExtraFee(invoice, reservation, out _))
            return null;

        var accountingContext = await LoadCrossPeriodInvoiceAccountingContextAsync(invoice);
        var apportionableIncomeLines = await GetApportionableIncomeChargeLinesAsync(invoice, reservation, accountingContext);
        if (!TryApplyApportionedCrossPeriodLinesFromOriginal(
                invoice,
                firstPeriodInvoice,
                secondPeriodInvoice,
                reservation,
                apportionableIncomeLines,
                accountingContext.CostCodeById,
                accountingContext.Office?.DepartureFeeCcId))
        {
            return null;
        }

        firstPeriodInvoice.TotalAmount = firstPeriodInvoice.LedgerLines.Sum(l => l.Amount);
        secondPeriodInvoice.TotalAmount = secondPeriodInvoice.LedgerLines.Sum(l => l.Amount);
        return (firstPeriodInvoice, secondPeriodInvoice);
    }

    private async Task<Invoice> ResolveInvoiceForOwnerShareAsync(Invoice invoice)
    {
        if (!InvoiceCrossesAccountingPeriodBoundary(invoice) || invoice.AccountingPeriod == default)
            return invoice;

        var apportionedSlices = await TryBuildCrossPeriodApportionedSlicesAsync(invoice);
        if (apportionedSlices == null)
            return invoice;

        var (firstPeriodInvoice, secondPeriodInvoice) = apportionedSlices.Value;
        if (firstPeriodInvoice.AccountingPeriod == invoice.AccountingPeriod)
            return firstPeriodInvoice;

        if (secondPeriodInvoice.AccountingPeriod == invoice.AccountingPeriod)
            return secondPeriodInvoice;

        return invoice;
    }

    private async Task<Invoice> ResolveApportionedSliceForPaymentAsync(Invoice source, DateOnly accountingPeriod)
    {
        if (InvoiceCrossesMoreThanTwoAccountingMonths(source))
        {
            var monthSlices = await TryBuildMultiMonthApportionedSlicesAsync(source);
            var monthSlice = monthSlices?.FirstOrDefault(slice => slice.AccountingPeriod == accountingPeriod);
            if (monthSlice != null)
                return monthSlice;
        }

        var apportionedSlices = await TryBuildCrossPeriodApportionedSlicesAsync(source);
        if (apportionedSlices.HasValue)
        {
            var (firstPeriodInvoice, secondPeriodInvoice) = apportionedSlices.Value;
            if (firstPeriodInvoice.AccountingPeriod == accountingPeriod)
                return firstPeriodInvoice;
            if (secondPeriodInvoice.AccountingPeriod == accountingPeriod)
                return secondPeriodInvoice;
        }

        var periodTaggedInvoice = CloneInvoiceForPaymentAccountingPeriod(source, accountingPeriod);
        return await ResolveInvoiceForOwnerShareAsync(periodTaggedInvoice);
    }

    private static bool InvoiceCrossesMoreThanTwoAccountingMonths(Invoice invoice)
    {
        if (!TryGetPrimaryCrossMonthRentalDateRange(invoice, out var rentalStart, out var rentalEnd))
            return false;

        var monthCount = 0;
        var lastMonth = FirstDayOfMonth(rentalEnd);
        for (var month = FirstDayOfMonth(rentalStart); month <= lastMonth; month = month.AddMonths(1))
            monthCount++;

        if (monthCount < 3)
            return false;

        if (monthCount == 3 && CountInclusiveDays(rentalStart, rentalEnd) < 31)
            return false;

        return true;
    }

    private async Task<(JournalEntry? Entry, string? DecisionMessage, bool PostAsStandardInvoice)> CreateJournalEntriesFromMultiMonthCrossPeriodInvoiceAsync(Invoice invoice, Guid currentUser)
    {
        var slices = await TryBuildMultiMonthApportionedSlicesAsync(invoice);
        if (slices == null || slices.Count < 3)
            return (null, "Could not apportion the invoice charges across every accounting period.", false);

        var accountingContext = await LoadCrossPeriodInvoiceAccountingContextAsync(invoice);
        var originalChargeTotal = SumInvoiceChargeLines(invoice, accountingContext.CostCodeById);
        var splitChargeTotal = slices.Sum(slice => SumInvoiceChargeLines(slice, accountingContext.CostCodeById));
        if (originalChargeTotal != splitChargeTotal)
            return (null, $"Split charge total ({splitChargeTotal:0.00}) does not match the original invoice charge total ({originalChargeTotal:0.00}).", false);

        if (slices.Any(slice => SumInvoiceChargeLines(slice, accountingContext.CostCodeById) == 0))
            return (null, "A period slice has zero charges; posting as a single journal entry.", true);

        var chartOfAccounts = accountingContext.ChartOfAccounts.ToList();
        var allInvoiceEntries = await GetAllJournalEntriesForInvoiceAsync(invoice.OrganizationId, invoice.OfficeId, invoice.InvoiceId);
        var retainedEntryIds = new HashSet<Guid>();
        JournalEntry? firstEntry = null;
        var referenceYear = invoice.AccountingPeriod != default ? invoice.AccountingPeriod.Year : invoice.InvoiceDate.Year;
        var hasCrossingRental = invoice.LedgerLines.Any(line => line.Amount != 0 && IsCrossMonthRentalLine(line, referenceYear));

        foreach (var slice in slices)
        {
            var existingEntries = FilterInvoiceJournalEntriesForAccountingPeriod(allInvoiceEntries, slice.AccountingPeriod);
            var entry = await UpsertCrossPeriodSliceJournalEntryAsync(slice, invoice.InvoiceId, chartOfAccounts, accountingContext.AccountingOffice, existingEntries, currentUser);
            firstEntry ??= entry;
            if (entry != null)
                retainedEntryIds.Add(entry.JournalEntryId);

            if (hasCrossingRental && TryGetInvoiceRentalLineAmount(slice, out _))
            {
                var rentPlus4000Base = await GetInvoiceRentPlus4000BaseAsync(slice);
                var ownerShare = await UpsertJournalEntryFromInvoiceForOwnerShareAsync(slice, rentPlus4000Base, existingEntries, currentUser);
                if (ownerShare != null)
                    retainedEntryIds.Add(ownerShare.JournalEntryId);
            }

            await DeleteJournalEntriesExceptAsync(existingEntries.Where(IsInvoiceChargeOrOwnerExpectedJournalEntry), retainedEntryIds, invoice.OrganizationId, currentUser);
        }

        await LogInvoiceSplitDecisionAsync(invoice, split: true, slices[0], slices[^1], message: "Cross-period split applied.");
        return (firstEntry, null, false);
    }

    private async Task<List<Invoice>?> TryBuildMultiMonthApportionedSlicesAsync(Invoice invoice)
    {
        if (!InvoiceCrossesMoreThanTwoAccountingMonths(invoice))
            return null;

        if (!invoice.ReservationId.HasValue || invoice.ReservationId == Guid.Empty)
            return null;

        var slices = CreateMultiMonthCrossPeriodSlices(invoice);
        if (slices == null)
            return null;

        var reservation = await _reservationRepository.GetReservationByIdAsync(invoice.ReservationId.Value, invoice.OrganizationId);
        if (reservation == null)
            return null;

        if (TryGetNaFrequencyExtraFee(invoice, reservation, out _))
            return null;

        var accountingContext = await LoadCrossPeriodInvoiceAccountingContextAsync(invoice);
        var apportionableIncomeLines = await GetApportionableIncomeChargeLinesAsync(invoice, reservation, accountingContext);
        if (!TryApplyMultiMonthApportionedLines(invoice, slices, reservation, apportionableIncomeLines, accountingContext.CostCodeById, accountingContext.Office?.DepartureFeeCcId))
            return null;

        foreach (var slice in slices)
            slice.TotalAmount = slice.LedgerLines.Sum(line => line.Amount);

        return slices;
    }

    private static List<Invoice>? CreateMultiMonthCrossPeriodSlices(Invoice source)
    {
        if (!TryGetPrimaryCrossMonthRentalDateRange(source, out var rentalStart, out var rentalEnd))
            return null;

        var slices = new List<Invoice>();
        var lastMonth = FirstDayOfMonth(rentalEnd);
        for (var month = FirstDayOfMonth(rentalStart); month <= lastMonth; month = month.AddMonths(1))
        {
            var monthEnd = LastDayOfMonth(month);
            var start = rentalStart > month ? rentalStart : month;
            var end = rentalEnd < monthEnd ? rentalEnd : monthEnd;
            if (start > end)
                continue;

            slices.Add(CloneInvoiceForCrossPeriodSlice(source, start, end, month));
        }

        return slices.Count > 2 ? slices : null;
    }

    private static bool TryApplyMultiMonthApportionedLines(Invoice originalInvoice, List<Invoice> slices, Reservation reservation, IReadOnlyList<LedgerLine> apportionableIncomeLines, IReadOnlyDictionary<int, CostCode> costCodeById, int? departureFeeCostCodeId)
    {
        if (slices.Count < 3)
            return false;

        var referenceYear = originalInvoice.AccountingPeriod != default ? originalInvoice.AccountingPeriod.Year : originalInvoice.InvoiceDate.Year;
        var crossingRentals = originalInvoice.LedgerLines.Where(line => line.Amount != 0 && IsCrossMonthRentalLine(line, referenceYear)).ToList();
        if (crossingRentals.Count == 0)
            return true;

        var primaryRental = crossingRentals[0];
        if (!TryParseRentalFeeDateRange(primaryRental.Description, referenceYear, out var rentalStart, out var rentalEnd))
            return false;

        var sliceDays = new List<int>();
        foreach (var slice in slices)
        {
            if (!TryGetSliceDateRange(slice, out var sliceStart, out var sliceEnd))
                return false;

            var days = CountInclusiveDays(sliceStart, sliceEnd);
            if (days <= 0)
                return false;

            sliceDays.Add(days);
            slice.LedgerLines.Clear();
        }

        var rentalPeriodMatchedAdHocLines = GetRentalPeriodMatchedAdHocLines(originalInvoice, reservation, costCodeById, referenceYear, rentalStart, rentalEnd, primaryRental).ToList();
        var rentalRangeMatchedIncomeLines = apportionableIncomeLines.Where(line => TryParseDescriptionDateRange(line.Description, referenceYear, out var lineStart, out var lineEnd) && lineStart == rentalStart && lineEnd == rentalEnd).ToList();
        var undatedProrateChargeLines = apportionableIncomeLines.Where(line => !TryParseDescriptionDateRange(line.Description, referenceYear, out _, out _)).ToList();
        var rentalPeriodMatchedLineKeys = rentalPeriodMatchedAdHocLines.Concat(rentalRangeMatchedIncomeLines).Concat(undatedProrateChargeLines).Select(GetInvoiceLineKey).ToHashSet(StringComparer.Ordinal);
        var pooledLines = crossingRentals.Cast<LedgerLine>().Concat(rentalRangeMatchedIncomeLines).Concat(undatedProrateChargeLines).Concat(GetSplitPoolExtraFeeLines(originalInvoice, reservation, costCodeById)).Concat(rentalPeriodMatchedAdHocLines).GroupBy(GetInvoiceLineKey).Select(group => group.First()).ToList();

        foreach (var line in pooledLines)
        {
            if (!TryApportionAmountAcrossSliceDays(line.Amount, sliceDays, out var amounts))
                return false;

            var hasDateRange = TryParseDescriptionDateRange(line.Description, referenceYear, out _, out _);
            for (var index = 0; index < slices.Count; index++)
            {
                if (amounts[index] == 0)
                    continue;

                if (!TryGetSliceDateRange(slices[index], out var sliceStart, out var sliceEnd))
                    return false;

                slices[index].LedgerLines.Add(hasDateRange ? CreateApportionedDatedChargeLine(line, amounts[index], sliceStart, sliceEnd) : CreateApportionedFeeLine(line, amounts[index]));
            }
        }

        var oneTimeLines = GetOneTimeFeeLines(originalInvoice, reservation, costCodeById, departureFeeCostCodeId ?? 0).Where(line => !rentalPeriodMatchedLineKeys.Contains(GetInvoiceLineKey(line))).ToList();
        foreach (var oneTimeLine in oneTimeLines)
        {
            var targetSlice = ShouldAssignDepartureFeeToSecondPeriod(oneTimeLine, reservation, departureFeeCostCodeId ?? 0) ? slices[^1] : slices[0];
            targetSlice.LedgerLines.Add(CreateApportionedFeeLine(oneTimeLine, oneTimeLine.Amount));
        }

        var occurrenceExtraFeeLines = GetOccurrenceExtraFeeLines(originalInvoice, reservation).Where(line => !rentalPeriodMatchedLineKeys.Contains(GetInvoiceLineKey(line))).ToList();
        if (!TryApplyOccurrenceExtraFeesToMonthSlices(slices, reservation, occurrenceExtraFeeLines))
            return false;

        var maidTemplate = originalInvoice.LedgerLines.FirstOrDefault(line => line.Amount != 0 && line.Description.StartsWith("Maid Service", StringComparison.Ordinal));
        if (!TryApplyMaidServiceToMonthSlices(slices, reservation, rentalStart, rentalEnd, maidTemplate))
            return false;

        if (!TryApplyDatedOneTimeInvoiceChargeLinesToMonthSlices(originalInvoice, slices, pooledLines, oneTimeLines, occurrenceExtraFeeLines, maidTemplate, costCodeById, referenceYear, rentalStart, rentalEnd, sliceDays))
            return false;

        foreach (var slice in slices)
            slice.TotalAmount = slice.LedgerLines.Sum(line => line.Amount);

        return true;
    }

    private static bool TryApportionAmountAcrossSliceDays(decimal originalAmount, IReadOnlyList<int> sliceDays, out decimal[] amounts)
    {
        amounts = new decimal[sliceDays.Count];
        var totalDays = sliceDays.Sum();
        if (totalDays <= 0 || sliceDays.Any(days => days < 0))
            return false;

        var dailyRate = originalAmount / totalDays;
        decimal assigned = 0;
        for (var index = 0; index < sliceDays.Count - 1; index++)
        {
            amounts[index] = Math.Round(dailyRate * sliceDays[index], 2, MidpointRounding.AwayFromZero);
            assigned += amounts[index];
        }

        amounts[^1] = originalAmount - assigned;
        return true;
    }

    private static bool TryApplyOccurrenceExtraFeesToMonthSlices(List<Invoice> slices, Reservation reservation, IReadOnlyList<LedgerLine> occurrenceLines)
    {
        if (occurrenceLines.Count == 0)
            return true;

        if (!TryGetSliceDateRange(slices[0], out var firstStart, out _))
            return false;

        if (!TryGetSliceDateRange(slices[^1], out _, out var lastEnd))
            return false;

        var frequencyByDescription = BuildExtraFeeFrequencyByDescription(reservation);
        foreach (var line in occurrenceLines)
        {
            if (!frequencyByDescription.TryGetValue(line.Description, out var frequency))
                return false;

            var occurrences = GetScheduledOccurrenceDates(firstStart, firstStart, lastEnd, frequency);
            if (occurrences.Count == 0)
                return false;

            var counts = new int[slices.Count];
            for (var index = 0; index < slices.Count; index++)
            {
                if (!TryGetSliceDateRange(slices[index], out var sliceStart, out var sliceEnd))
                    return false;

                counts[index] = occurrences.Count(date => date >= sliceStart && date <= sliceEnd);
            }

            if (counts.Sum() != occurrences.Count)
                return false;

            var occupied = Enumerable.Range(0, slices.Count).Where(index => counts[index] > 0).ToList();
            if (occupied.Count == 1)
            {
                slices[occupied[0]].LedgerLines.Add(CreateApportionedFeeLine(line, line.Amount));
                continue;
            }

            var perOccurrence = line.Amount / occurrences.Count;
            decimal assigned = 0;
            for (var occupiedIndex = 0; occupiedIndex < occupied.Count - 1; occupiedIndex++)
            {
                var amount = Math.Round(perOccurrence * counts[occupied[occupiedIndex]], 2, MidpointRounding.AwayFromZero);
                assigned += amount;
                slices[occupied[occupiedIndex]].LedgerLines.Add(CreateApportionedFeeLine(line, amount));
            }

            slices[occupied[^1]].LedgerLines.Add(CreateApportionedFeeLine(line, line.Amount - assigned));
        }

        return true;
    }

    private static bool TryApplyMaidServiceToMonthSlices(List<Invoice> slices, Reservation reservation, DateOnly rentalStart, DateOnly rentalEnd, LedgerLine? maidTemplate)
    {
        if (maidTemplate == null)
            return true;

        if (!TryGetMaidServiceVisitCount(maidTemplate, out var originalVisitCount))
            return false;

        if (!TryGetSliceDateRange(slices[0], out var firstStart, out _))
            return false;

        if (!TryGetSliceDateRange(slices[^1], out _, out var lastEnd))
            return false;

        if (!TryResolveBilledMaidServiceOccurrenceDates(reservation, firstStart, lastEnd, rentalStart, rentalEnd, originalVisitCount, out var occurrenceDates))
            return false;

        var counts = new int[slices.Count];
        for (var index = 0; index < slices.Count; index++)
        {
            if (!TryGetSliceDateRange(slices[index], out var sliceStart, out var sliceEnd))
                return false;

            counts[index] = occurrenceDates.Count(date => date >= sliceStart && date <= sliceEnd);
            RemoveMaidServiceLines(slices[index]);
        }

        if (counts.Sum() != occurrenceDates.Count)
            return false;

        for (var index = 0; index < slices.Count; index++)
        {
            if (counts[index] > 0)
                slices[index].LedgerLines.Add(CreateApportionedMaidServiceLine(maidTemplate, counts[index], reservation.MaidServiceFee));
        }

        return true;
    }

    private static bool TryApplyDatedOneTimeInvoiceChargeLinesToMonthSlices(Invoice originalInvoice, List<Invoice> slices, IReadOnlyList<LedgerLine> pooledLines, IReadOnlyList<LedgerLine> oneTimeLines, IReadOnlyList<LedgerLine> occurrenceLines, LedgerLine? maidTemplate, IReadOnlyDictionary<int, CostCode> costCodeById, int referenceYear, DateOnly rentalStart, DateOnly rentalEnd, IReadOnlyList<int> sliceDays)
    {
        var processedLineKeys = pooledLines.Concat(oneTimeLines).Concat(occurrenceLines).Select(GetInvoiceLineKey).ToHashSet(StringComparer.Ordinal);
        if (maidTemplate != null)
            processedLineKeys.Add(GetInvoiceLineKey(maidTemplate));

        if (!TryGetSliceDateRange(slices[0], out var firstStart, out _))
            return false;

        if (!TryGetSliceDateRange(slices[^1], out _, out var lastEnd))
            return false;

        foreach (var line in originalInvoice.LedgerLines.Where(item => item.Amount != 0))
        {
            if (processedLineKeys.Contains(GetInvoiceLineKey(line)))
                continue;

            costCodeById.TryGetValue(line.CostCodeId, out var costCode);
            if (IsPaymentLedgerLine(costCode))
                continue;

            if (TryParseDescriptionDateRange(line.Description, referenceYear, out var lineStart, out var lineEnd) && lineStart == rentalStart && lineEnd == rentalEnd && IsProrateChargeByTransactionType(costCode))
            {
                if (!TryApportionAmountAcrossSliceDays(line.Amount, sliceDays, out var amounts))
                    return false;

                for (var index = 0; index < slices.Count; index++)
                {
                    if (amounts[index] == 0)
                        continue;

                    if (!TryGetSliceDateRange(slices[index], out var sliceStart, out var sliceEnd))
                        return false;

                    slices[index].LedgerLines.Add(CreateApportionedDatedChargeLine(line, amounts[index], sliceStart, sliceEnd));
                }

                continue;
            }

            var effectiveLineDate = line.LedgerLineDate != default ? line.LedgerLineDate : originalInvoice.InvoiceDate;
            var assigned = false;
            foreach (var slice in slices)
            {
                if (!TryGetSliceDateRange(slice, out var sliceStart, out var sliceEnd))
                    return false;

                if (effectiveLineDate >= sliceStart && effectiveLineDate <= sliceEnd)
                {
                    slice.LedgerLines.Add(CreateApportionedFeeLine(line, line.Amount));
                    assigned = true;
                    break;
                }
            }

            if (assigned)
                continue;

            if (IsOneTimeChargeByTransactionType(costCode) && effectiveLineDate < firstStart)
            {
                slices[0].LedgerLines.Add(CreateApportionedFeeLine(line, line.Amount));
                continue;
            }

            if (IsOneTimeChargeByTransactionType(costCode) && effectiveLineDate > lastEnd)
            {
                slices[^1].LedgerLines.Add(CreateApportionedFeeLine(line, line.Amount));
                continue;
            }

            return false;
        }

        return true;
    }

    private async Task<bool> TryPopulateCrossPeriodInvoiceLedgerLinesAsync(Invoice sliceInvoice, Reservation reservation)
    {
        if (!TryParseInvoicePeriod(sliceInvoice.InvoicePeriod, out var periodStart, out var periodEnd))
            return false;

        var invoiceDate = sliceInvoice.InvoiceDate != default ? sliceInvoice.InvoiceDate : sliceInvoice.AccountingPeriod;
        var ledgerLines = await CreateLedgerLinesForReservationIdAsync(reservation, invoiceDate, periodStart, periodEnd);

        sliceInvoice.LedgerLines = ledgerLines;
        sliceInvoice.TotalAmount = ledgerLines.Sum(l => l.Amount);
        return true;
    }

    private static Dictionary<string, FrequencyType> BuildExtraFeeFrequencyByDescription(Reservation reservation)
    {
        // Extra fees are matched to invoice ledger lines by description (the cost code on the reservation
        // can drift away from what the invoice recorded, so it is not a reliable key). The ExtraFeeLine's
        // frequency is the authoritative signal for how the charge splits across accounting periods.
        var map = new Dictionary<string, FrequencyType>(StringComparer.Ordinal);
        foreach (var fee in reservation.ExtraFeeLines)
            map[fee.FeeDescription] = fee.FeeFrequency;
        return map;
    }

    // ChargeProrate and SecurityDepositWaiver join the cross-period day-ratio pool with rent (same split math).
    private static bool IsProrateChargeByTransactionType(CostCode? costCode)
        => costCode != null
            && costCode.TransactionType is TransactionType.ChargeProrate or TransactionType.SecurityDepositWaiver;

    private static bool IsOneTimeChargeByTransactionType(CostCode? costCode)
        => costCode != null
            && costCode.TransactionType is TransactionType.ChargeOneTime or TransactionType.SecurityDeposit;

    private static IEnumerable<LedgerLine> GetSplitPoolExtraFeeLines(Invoice invoice, Reservation reservation, IReadOnlyDictionary<int, CostCode> costCodeById)
    {
        // Daily and Monthly extra fees follow the tenant's days in each accounting period, exactly like
        // rent: Daily prorates naturally by day, Monthly splits by the day ratio. They join the rent
        // apportionment pool.
        var frequencyByDescription = BuildExtraFeeFrequencyByDescription(reservation);
        foreach (var line in invoice.LedgerLines.Where(l => l.Amount != 0))
        {
            if (!frequencyByDescription.TryGetValue(line.Description, out var frequency))
                continue;

            if (IsOccurrenceFrequency(frequency) || frequency == FrequencyType.NA)
                continue;

            costCodeById.TryGetValue(line.CostCodeId, out var costCode);
            if (IsProrateChargeByTransactionType(costCode))
                yield return line;
        }
    }

    private static IEnumerable<LedgerLine> GetProrateChargeLinesByTransactionType(Invoice invoice, Reservation reservation, IReadOnlyDictionary<int, CostCode> costCodeById)
    {
        var extraFeeDescriptions = reservation.ExtraFeeLines
            .Select(f => f.FeeDescription)
            .ToHashSet(StringComparer.Ordinal);

        var occurrenceExtraDescriptions = reservation.ExtraFeeLines
            .Where(f => IsOccurrenceFrequency(f.FeeFrequency) || f.FeeFrequency == FrequencyType.NA)
            .Select(f => f.FeeDescription)
            .ToHashSet(StringComparer.Ordinal);

        var referenceYear = invoice.AccountingPeriod != default
            ? invoice.AccountingPeriod.Year
            : invoice.InvoiceDate.Year;

        foreach (var line in invoice.LedgerLines.Where(l => l.Amount != 0))
        {
            if (TryParseRentalFeeDateRange(line.Description, referenceYear, out _, out _))
                continue;

            if (line.Description.StartsWith("Maid Service", StringComparison.Ordinal))
                continue;

            if (IsFirstInvoiceRentAccountFee(line.Description))
                continue;

            if (IsExtraFeeLineDescription(extraFeeDescriptions, line.Description))
                continue;

            if (occurrenceExtraDescriptions.Contains(line.Description))
                continue;

            costCodeById.TryGetValue(line.CostCodeId, out var costCode);
            if (IsPaymentLedgerLine(costCode))
                continue;

            if (IsProrateChargeByTransactionType(costCode))
                yield return line;
        }
    }

    /// <summary>An extra fee's line: its description, or (One Time with a Start Date) its description plus " (MM/dd)".</summary>
    private static bool IsExtraFeeLineDescription(HashSet<string> extraFeeDescriptions, string description)
        => extraFeeDescriptions.Contains(description)
            || extraFeeDescriptions.Any(fee => description.StartsWith(fee + " (", StringComparison.Ordinal) && description.EndsWith(")", StringComparison.Ordinal));

    private static IEnumerable<LedgerLine> GetOccurrenceExtraFeeLines(Invoice invoice, Reservation reservation)
    {
        // Weekly (and rarer EOW/Quarterly/BiAnnually/Annually) extra fees are billed in the month each
        // occurrence falls, exactly like maid service.
        var frequencyByDescription = BuildExtraFeeFrequencyByDescription(reservation);
        foreach (var line in invoice.LedgerLines.Where(l => l.Amount != 0))
        {
            if (frequencyByDescription.TryGetValue(line.Description, out var frequency)
                && IsOccurrenceFrequency(frequency))
            {
                yield return line;
            }
        }
    }

    private static bool IsOccurrenceFrequency(FrequencyType frequency)
        => frequency is FrequencyType.Weekly
            or FrequencyType.EOW
            or FrequencyType.Quarterly
            or FrequencyType.BiAnnually
            or FrequencyType.Annually;

    private static bool TryGetNaFrequencyExtraFee(Invoice invoice, Reservation reservation, out string description)
    {
        var frequencyByDescription = BuildExtraFeeFrequencyByDescription(reservation);
        foreach (var line in invoice.LedgerLines.Where(l => l.Amount != 0))
        {
            if (frequencyByDescription.TryGetValue(line.Description, out var frequency)
                && frequency == FrequencyType.NA)
            {
                description = line.Description;
                return true;
            }
        }

        description = string.Empty;
        return false;
    }

    private async Task<List<LedgerLine>> GetApportionableIncomeChargeLinesAsync(Invoice invoice, Reservation reservation)
    {
        var accountingContext = await LoadCrossPeriodInvoiceAccountingContextAsync(invoice);
        return await GetApportionableIncomeChargeLinesAsync(invoice, reservation, accountingContext);
    }

    private Task<List<LedgerLine>> GetApportionableIncomeChargeLinesAsync(Invoice invoice, Reservation reservation, CrossPeriodInvoiceAccountingContext accountingContext)
    {
        // Non-rent ledger lines whose cost code is ChargeProrate or SecurityDepositWaiver (including SDW).
        // These join the day-ratio apportionment pool with the crossing rental fee. One-time charges
        // (Security Deposit, departure fee, etc.) are handled in GetOneTimeFeeLines instead. Extra-fee
        // lines are routed by frequency; maid service and payments have their own handling.
        var matchedLines = GetProrateChargeLinesByTransactionType(invoice, reservation, accountingContext.CostCodeById).ToList();
        return Task.FromResult(matchedLines);
    }

    private async Task<decimal> SumInvoiceChargeLinesAsync(Invoice invoice)
    {
        var costCodeById = await LoadCostCodeByOfficeIdAsync(invoice.OrganizationId, invoice.OfficeId);
        return SumInvoiceChargeLines(invoice, costCodeById);
    }

    private static decimal SumInvoiceChargeLines(Invoice invoice, IReadOnlyDictionary<int, CostCode> costCodeById)
    {
        return invoice.LedgerLines
            .Where(l => l.Amount != 0)
            .Where(l =>
            {
                costCodeById.TryGetValue(l.CostCodeId, out var costCode);
                return !IsPaymentLedgerLine(costCode);
            })
            .Sum(l => l.Amount);
    }

    private static string BuildCrossPeriodChargeBreakdown(Invoice original, Invoice firstSlice, Invoice secondSlice, IReadOnlyDictionary<int, CostCode> costCodeById)
    {

        string FormatSection(string label, Invoice invoice)
        {
            var parts = invoice.LedgerLines
                .Where(l => l.Amount != 0)
                .Where(l =>
                {
                    costCodeById.TryGetValue(l.CostCodeId, out var costCode);
                    return !IsPaymentLedgerLine(costCode);
                })
                .Select(l =>
                {
                    costCodeById.TryGetValue(l.CostCodeId, out var costCode);
                    var code = costCode?.Code ?? "?";
                    return $"{l.Description}={l.Amount:0.00}[cc {code}]";
                });

            return $"{label}: {string.Join("; ", parts)}";
        }

        var message = string.Join(" || ",
            FormatSection("ORIGINAL", original),
            FormatSection($"P1 {firstSlice.AccountingPeriod:MM'/'yyyy}", firstSlice),
            FormatSection($"P2 {secondSlice.AccountingPeriod:MM'/'yyyy}", secondSlice));

        return message.Length > 2000 ? message[..2000] : message;
    }

    private async Task DeleteJournalEntriesForInvoiceChargesAsync(Invoice invoice)
    {
        await DeleteJournalEntriesForSourceByKindAsync(
            invoice.OrganizationId,
            invoice.OfficeId,
            SourceType.Invoice,
            invoice.InvoiceId,
            JournalEntryKind.Charge);

        await DeleteJournalEntriesForSourceByKindAsync(
            invoice.OrganizationId,
            invoice.OfficeId,
            SourceType.Invoice,
            invoice.InvoiceId,
            JournalEntryKind.OwnerExpected);

        await DeleteJournalEntriesForSourceAsync(
            invoice.OrganizationId,
            invoice.OfficeId,
            (int)SourceType.OwnerDistribution,
            invoice.InvoiceId);
    }

    private async Task LogInvoiceSplitDecisionAsync(Invoice invoice, bool split, Invoice? firstPeriodInvoice = null, Invoice? secondPeriodInvoice = null, string? message = null)
    {
        var propertyId = await ResolveInvoicePropertyIdAsync(invoice);
        TryGetInvoiceRentalLedgerLine(invoice, out var rentalLine);
        var chargeTotal = await SumInvoiceChargeLinesAsync(invoice);
        var originalAmount = TryGetInvoiceRentalLineAmount(invoice, out var rentalAmount) ? rentalAmount : chargeTotal;

        decimal? firstAmount = null;
        decimal? secondAmount = null;
        string? firstPeriod = null;
        string? secondPeriod = null;

        if (split && firstPeriodInvoice != null && secondPeriodInvoice != null)
        {
            firstPeriod = firstPeriodInvoice.InvoicePeriod;
            secondPeriod = secondPeriodInvoice.InvoicePeriod;
            firstAmount = await SumInvoiceChargeLinesAsync(firstPeriodInvoice);
            secondAmount = await SumInvoiceChargeLinesAsync(secondPeriodInvoice);
        }
        else
        {
            firstPeriod = TryFormatBillingPeriodFromRental(invoice) ?? invoice.InvoicePeriod;
            firstAmount = chargeTotal;
        }

        await LogAccountingLogAsync(new AccountingLog
        {
            OrganizationId = invoice.OrganizationId,
            OfficeId = invoice.OfficeId,
            PropertyId = propertyId,
            InvoiceId = invoice.InvoiceId,
            OriginalAmount = originalAmount,
            RentalLine = rentalLine?.Description,
            Split = split,
            FirstPeriod = firstPeriod,
            SecondPeriod = secondPeriod,
            FirstAmount = firstAmount,
            SecondAmount = secondAmount,
            Message = message
        });
    }
    #endregion

    #region Cross-Period Invoice Journal Entry Static Helpers
    private static readonly Regex DescriptionPeriodRegex = new(@"\((?<start>\d{2}/\d{2})-(?<end>\d{2}/\d{2})\)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private async Task<bool> TryUseCrossPeriodInvoiceJournalEntryPathAsync(Invoice invoice)
    {
        if (!TryGetInvoiceRentalLedgerLine(invoice, out _))
            return false;

        if (!InvoiceCrossesAccountingPeriodBoundary(invoice))
            return false;

        if (!invoice.ReservationId.HasValue || invoice.ReservationId == Guid.Empty)
            return false;

        if (!TryCreateCrossPeriodInvoiceSlices(invoice, out _, out _))
        {
            await LogInvoiceSplitDecisionAsync(invoice, split: false, message: "Could not resolve cross-period date ranges from the rental fee ledger line.");
            return false;
        }

        return true;
    }

    private static bool InvoiceCrossesAccountingPeriodBoundary(Invoice invoice)
        => TryGetPrimaryCrossMonthRentalDateRange(invoice, out _, out _);

    private static bool TryGetPrimaryCrossMonthRentalDateRange(Invoice invoice, out DateOnly rentalStart, out DateOnly rentalEnd)
    {
        rentalStart = default;
        rentalEnd = default;

        var referenceYear = invoice.AccountingPeriod != default
            ? invoice.AccountingPeriod.Year
            : invoice.InvoiceDate.Year;

        foreach (var line in invoice.LedgerLines.Where(l => l.Amount != 0))
        {
            if (!TryParseRentalFeeDateRange(line.Description, referenceYear, out var start, out var end))
                continue;

            if (start.Year == end.Year && start.Month == end.Month)
                continue;

            rentalStart = start;
            rentalEnd = end;
            return true;
        }

        return false;
    }

    private static string? TryFormatBillingPeriodFromRental(Invoice invoice)
    {
        if (!TryGetPrimaryCrossMonthRentalDateRange(invoice, out var rentalStart, out var rentalEnd)
            && !TryGetAnyRentalDateRange(invoice, out rentalStart, out rentalEnd))
        {
            return null;
        }

        return FormatInvoicePeriod(rentalStart, rentalEnd);
    }

    private static bool TryGetAnyRentalDateRange(Invoice invoice, out DateOnly rentalStart, out DateOnly rentalEnd)
    {
        rentalStart = default;
        rentalEnd = default;

        if (!TryGetInvoiceRentalLedgerLine(invoice, out var rentalLine))
            return false;

        var referenceYear = invoice.AccountingPeriod != default
            ? invoice.AccountingPeriod.Year
            : invoice.InvoiceDate.Year;

        return TryParseRentalFeeDateRange(rentalLine.Description, referenceYear, out rentalStart, out rentalEnd);
    }

    private static bool TryGetInvoiceRentalLedgerLine(Invoice invoice, out LedgerLine rentalLine)
    {
        rentalLine = null!;
        var referenceYear = invoice.AccountingPeriod != default
            ? invoice.AccountingPeriod.Year
            : invoice.InvoiceDate.Year;

        foreach (var line in invoice.LedgerLines)
        {
            if (!TryParseRentalFeeDateRange(line.Description, referenceYear, out _, out _))
                continue;

            rentalLine = line;
            return true;
        }

        return false;
    }

    private static string BuildInvoiceJournalEntryMemo(Invoice invoice, IReadOnlyList<LedgerLine> chargeLines)
    {
        if (TryGetInvoiceRentalLedgerLine(invoice, out var rentalLine))
            return BuildInvoiceMemo(invoice.InvoiceCode, rentalLine.Description);

        var primaryChargeLine = chargeLines.FirstOrDefault(line => !string.IsNullOrWhiteSpace(line.Description));
        if (primaryChargeLine != null)
            return BuildInvoiceMemo(invoice.InvoiceCode, primaryChargeLine.Description);

        return BuildInvoiceMemo(invoice.InvoiceCode, "Charges");
    }

    private static bool TryGetInvoiceRentalLineAmount(Invoice invoice, out decimal rentalAmount)
    {
        rentalAmount = 0m;
        var referenceYear = invoice.AccountingPeriod != default
            ? invoice.AccountingPeriod.Year
            : invoice.InvoiceDate.Year;

        var rentalLines = invoice.LedgerLines
            .Where(l => l.Amount != 0)
            .Where(l => TryParseRentalFeeDateRange(l.Description, referenceYear, out _, out _))
            .ToList();
        if (rentalLines.Count == 0)
            return false;

        rentalAmount = rentalLines.Sum(l => l.Amount);
        return true;
    }

    private static bool TryParseInvoicePeriod(string? invoicePeriod, out DateOnly periodStart, out DateOnly periodEnd)
    {
        periodStart = default;
        periodEnd = default;

        if (string.IsNullOrWhiteSpace(invoicePeriod))
            return false;

        var parts = invoicePeriod.Split('-', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
            return false;

        if (!DateOnly.TryParse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.None, out periodStart)
            || !DateOnly.TryParse(parts[1], CultureInfo.InvariantCulture, DateTimeStyles.None, out periodEnd))
            return false;

        return periodEnd >= periodStart;
    }

    private static bool TryParseRentalFeeDateRange(string? description, int referenceYear, out DateOnly rentalStart, out DateOnly rentalEnd)
        => InvoiceBillingDays.TryParseRentalFeePeriod(description, referenceYear, out rentalStart, out rentalEnd);

    private static bool TryParseDescriptionDateRange(string? description, int referenceYear, out DateOnly rangeStart, out DateOnly rangeEnd)
    {
        rangeStart = default;
        rangeEnd = default;

        if (string.IsNullOrWhiteSpace(description))
            return false;

        var match = DescriptionPeriodRegex.Match(description.Trim());
        if (!match.Success)
            return false;

        if (!TryParseMonthDay(match.Groups["start"].Value, referenceYear, out rangeStart))
            return false;

        if (!TryParseMonthDay(match.Groups["end"].Value, referenceYear, out rangeEnd))
            return false;

        if (rangeEnd < rangeStart)
            rangeEnd = rangeEnd.AddYears(1);

        return true;
    }

    private static bool TryParseMonthDay(string monthDay, int year, out DateOnly date)
    {
        date = default;
        var parts = monthDay.Split('/');
        if (parts.Length != 2)
            return false;

        if (!int.TryParse(parts[0], out var month) || !int.TryParse(parts[1], out var day))
            return false;

        try
        {
            date = new DateOnly(year, month, day);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static bool TryApplyApportionedCrossPeriodLinesFromOriginal(Invoice originalInvoice, Invoice firstSlice, Invoice secondSlice, Reservation reservation, IReadOnlyList<LedgerLine> apportionableIncomeLines, IReadOnlyDictionary<int, CostCode> costCodeById, int? departureFeeCostCodeId = null)
    {
        var referenceYear = originalInvoice.AccountingPeriod != default
            ? originalInvoice.AccountingPeriod.Year
            : originalInvoice.InvoiceDate.Year;

        var crossingRentals = originalInvoice.LedgerLines
            .Where(l => l.Amount != 0 && IsCrossMonthRentalLine(l, referenceYear))
            .ToList();

        if (crossingRentals.Count == 0)
            return true;

        var primaryRental = crossingRentals[0];
        if (!TryGetCrossMonthApportionmentDays(primaryRental, referenceYear, reservation, out var firstDays, out var totalDays))
            return false;

        if (!TryParseRentalFeeDateRange(primaryRental.Description, referenceYear, out var rentalStart, out var rentalEnd))
            return false;

        var firstMonthEnd = LastDayOfMonth(rentalStart);
        var secondMonthStart = FirstDayOfMonth(rentalEnd);
        var firstPeriodEnd = rentalEnd < firstMonthEnd ? rentalEnd : firstMonthEnd;
        var secondPeriodStart = rentalStart > secondMonthStart ? rentalStart : secondMonthStart;

        // Rebuild both accounting-period slices purely from the ORIGINAL invoice's charge lines. This
        // deliberately discards the reservation-regenerated seed so a slice can never carry a charge the
        // invoice did not actually have (e.g. a maid line that was never billed, or a fee whose cost code
        // drifted on the reservation). Every charge is re-added in apportioned form, so the two slices
        // always sum back to the original invoice.
        firstSlice.LedgerLines.Clear();
        secondSlice.LedgerLines.Clear();

        // Day-ratio pool (splits with the tenant's days, like rent): the crossing rental, eligible
        // ad-hoc/income lines whose description date range matches the rental range, and Daily/Monthly
        // extra fees.
        var rentalPeriodMatchedAdHocLines = GetRentalPeriodMatchedAdHocLines(
            originalInvoice,
            reservation,
            costCodeById,
            referenceYear,
            rentalStart,
            rentalEnd,
            primaryRental).ToList();
        var rentalRangeMatchedIncomeLines = apportionableIncomeLines
            .Where(line => TryParseDescriptionDateRange(line.Description, referenceYear, out var lineStart, out var lineEnd)
                && lineStart == rentalStart
                && lineEnd == rentalEnd)
            .ToList();
        var undatedProrateChargeLines = apportionableIncomeLines
            .Where(line => !TryParseDescriptionDateRange(line.Description, referenceYear, out _, out _))
            .ToList();
        var rentalPeriodMatchedLineKeys = rentalPeriodMatchedAdHocLines
            .Concat(rentalRangeMatchedIncomeLines)
            .Concat(undatedProrateChargeLines)
            .Select(GetInvoiceLineKey)
            .ToHashSet(StringComparer.Ordinal);
        var pooledLines = crossingRentals
            .Cast<LedgerLine>()
            .Concat(rentalRangeMatchedIncomeLines)
            .Concat(undatedProrateChargeLines)
            .Concat(GetSplitPoolExtraFeeLines(originalInvoice, reservation, costCodeById))
            .Concat(rentalPeriodMatchedAdHocLines)
            .GroupBy(GetInvoiceLineKey)
            .Select(g => g.First())
            .ToList();

        var totalPool = pooledLines.Sum(l => l.Amount);
        if (!TryApportionAmountByDayRatio(totalPool, firstDays, totalDays, out _, out _))
            return false;

        ApplyPooledMonthlyRecurringApportionment(
            firstSlice,
            secondSlice,
            pooledLines,
            referenceYear,
            rentalStart,
            rentalEnd,
            firstPeriodEnd,
            secondPeriodStart,
            firstDays,
            totalDays);

        // One-time / up-front charges (deposits, pet, and OneTime extra fees) stay entirely on
        // the first accounting period. Platform departure fees bill on the last stay month instead.
        var oneTimeLines = GetOneTimeFeeLines(originalInvoice, reservation, costCodeById, departureFeeCostCodeId ?? 0)
            .Where(line => !rentalPeriodMatchedLineKeys.Contains(GetInvoiceLineKey(line)))
            .ToList();
        foreach (var oneTimeLine in oneTimeLines)
        {
            var targetSlice = ShouldAssignDepartureFeeToSecondPeriod(oneTimeLine, reservation, departureFeeCostCodeId ?? 0) ? secondSlice : firstSlice;
            targetSlice.LedgerLines.Add(CreateApportionedFeeLine(oneTimeLine, oneTimeLine.Amount));
        }

        // Occurrence-based extra fees (weekly, EOW, quarterly, ...) bill in the month each occurrence falls.
        var occurrenceExtraFeeLines = GetOccurrenceExtraFeeLines(originalInvoice, reservation)
            .Where(line => !rentalPeriodMatchedLineKeys.Contains(GetInvoiceLineKey(line)))
            .ToList();
        if (!TryApplyOccurrenceExtraFeesToCrossPeriodSlices(firstSlice, secondSlice, reservation, occurrenceExtraFeeLines))
            return false;

        // Maid service bills per visit in the month each visit occurs.
        var maidTemplate = originalInvoice.LedgerLines
            .FirstOrDefault(l => l.Amount != 0 && l.Description.StartsWith("Maid Service", StringComparison.Ordinal));
        if (!TryApplyMaidServiceToCrossPeriodSlices(
                firstSlice,
                secondSlice,
                reservation,
                rentalStart,
                rentalEnd,
                maidTemplate))
            return false;

        if (!TryApplyDatedOneTimeInvoiceChargeLinesToCrossPeriodSlices(
                originalInvoice,
                firstSlice,
                secondSlice,
                pooledLines,
                oneTimeLines,
                occurrenceExtraFeeLines,
                maidTemplate,
                costCodeById,
                referenceYear,
                rentalStart,
                rentalEnd,
                firstDays,
                totalDays))
            return false;

        firstSlice.TotalAmount = firstSlice.LedgerLines.Sum(l => l.Amount);
        secondSlice.TotalAmount = secondSlice.LedgerLines.Sum(l => l.Amount);
        return true;
    }

    private static IEnumerable<LedgerLine> GetRentalPeriodMatchedAdHocLines(Invoice invoice, Reservation reservation, IReadOnlyDictionary<int, CostCode> costCodeById, int referenceYear, DateOnly rentalStart, DateOnly rentalEnd, LedgerLine primaryRentalLine)
    {
        var extraFeeDescriptions = reservation.ExtraFeeLines
            .Select(f => f.FeeDescription)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var line in invoice.LedgerLines.Where(l => l.Amount != 0))
        {
            if (line.LedgerLineId == primaryRentalLine.LedgerLineId)
                continue;

            if (line.Description.StartsWith("Maid Service", StringComparison.Ordinal))
                continue;

            if (IsExtraFeeLineDescription(extraFeeDescriptions, line.Description))
                continue;

            costCodeById.TryGetValue(line.CostCodeId, out var costCode);
            if (IsPaymentLedgerLine(costCode))
                continue;

            if (!IsProrateChargeByTransactionType(costCode))
                continue;

            if (!TryParseDescriptionDateRange(line.Description, referenceYear, out var lineStart, out var lineEnd))
                continue;

            if (lineStart == rentalStart && lineEnd == rentalEnd)
                yield return line;
        }
    }

    private static void ApplyPooledMonthlyRecurringApportionment(Invoice firstSlice, Invoice secondSlice, IReadOnlyList<LedgerLine> monthlyRecurringLines, int referenceYear, DateOnly rentalStart, DateOnly rentalEnd, DateOnly firstPeriodEnd, DateOnly secondPeriodStart, int firstDays, int totalDays)
    {
        foreach (var line in monthlyRecurringLines)
        {
            if (!TryApportionAmountByDayRatio(line.Amount, firstDays, totalDays, out var firstAmount, out var secondAmount))
                continue;

            if (TryParseDescriptionDateRange(line.Description, referenceYear, out _, out _))
            {
                firstSlice.LedgerLines.Add(CreateApportionedDatedChargeLine(line, firstAmount, rentalStart, firstPeriodEnd));
                secondSlice.LedgerLines.Add(CreateApportionedDatedChargeLine(line, secondAmount, secondPeriodStart, rentalEnd));
            }
            else
            {
                firstSlice.LedgerLines.Add(CreateApportionedFeeLine(line, firstAmount));
                secondSlice.LedgerLines.Add(CreateApportionedFeeLine(line, secondAmount));
            }
        }
    }

    private static bool TryApplyOccurrenceExtraFeesToCrossPeriodSlices(Invoice firstSlice, Invoice secondSlice, Reservation reservation, IReadOnlyList<LedgerLine> occurrenceLines)
    {
        if (occurrenceLines.Count == 0)
            return true;

        if (!TryGetSliceDateRange(firstSlice, out var slice1Start, out var slice1End))
            return false;

        if (!TryGetSliceDateRange(secondSlice, out var slice2Start, out var slice2End))
            return false;

        var billingPeriodStart = slice1Start;
        var billingPeriodEnd = slice2End;

        var frequencyByDescription = BuildExtraFeeFrequencyByDescription(reservation);

        foreach (var line in occurrenceLines)
        {
            if (!frequencyByDescription.TryGetValue(line.Description, out var frequency))
                return false;

            // Occurrences are anchored at the rental billing start, matching how the original line was
            // billed, then assigned to whichever accounting period each occurrence date falls in.
            var occurrences = GetScheduledOccurrenceDates(billingPeriodStart, billingPeriodStart, billingPeriodEnd, frequency);
            var totalOccurrences = occurrences.Count;
            if (totalOccurrences == 0)
                return false;

            var firstCount = occurrences.Count(d => d >= slice1Start && d <= slice1End);
            var secondCount = occurrences.Count(d => d >= slice2Start && d <= slice2End);
            if (firstCount + secondCount != totalOccurrences)
                return false;

            if (secondCount == 0)
            {
                firstSlice.LedgerLines.Add(CreateApportionedFeeLine(line, line.Amount));
            }
            else if (firstCount == 0)
            {
                secondSlice.LedgerLines.Add(CreateApportionedFeeLine(line, line.Amount));
            }
            else
            {
                var perOccurrence = line.Amount / totalOccurrences;
                var firstAmount = Math.Round(perOccurrence * firstCount, 2, MidpointRounding.AwayFromZero);
                var secondAmount = line.Amount - firstAmount;
                firstSlice.LedgerLines.Add(CreateApportionedFeeLine(line, firstAmount));
                secondSlice.LedgerLines.Add(CreateApportionedFeeLine(line, secondAmount));
            }
        }

        return true;
    }

    private static bool TryApplyMaidServiceToCrossPeriodSlices(Invoice firstSlice, Invoice secondSlice, Reservation reservation, DateOnly rentalStart, DateOnly rentalEnd, LedgerLine? maidTemplate)
    {
        if (maidTemplate == null)
            return true;

        if (!TryGetSliceDateRange(firstSlice, out var slice1Start, out var slice1End))
            return false;

        if (!TryGetSliceDateRange(secondSlice, out var slice2Start, out var slice2End))
            return false;

        if (!TryGetMaidServiceVisitCount(maidTemplate, out var originalVisitCount))
            return false;

        if (!TryResolveBilledMaidServiceOccurrenceDates(
                reservation,
                slice1Start,
                slice2End,
                rentalStart,
                rentalEnd,
                originalVisitCount,
                out var occurrenceDates))
            return false;

        var slice1Count = occurrenceDates.Count(d => d >= slice1Start && d <= slice1End);
        var slice2Count = occurrenceDates.Count(d => d >= slice2Start && d <= slice2End);

        if (slice1Count + slice2Count != occurrenceDates.Count)
            return false;

        RemoveMaidServiceLines(firstSlice);
        RemoveMaidServiceLines(secondSlice);

        if (slice1Count > 0)
            firstSlice.LedgerLines.Add(CreateApportionedMaidServiceLine(maidTemplate, slice1Count, reservation.MaidServiceFee));

        if (slice2Count > 0)
            secondSlice.LedgerLines.Add(CreateApportionedMaidServiceLine(maidTemplate, slice2Count, reservation.MaidServiceFee));

        return true;
    }

    private static bool TryApplyDatedOneTimeInvoiceChargeLinesToCrossPeriodSlices(Invoice originalInvoice, Invoice firstSlice, Invoice secondSlice, IReadOnlyList<LedgerLine> pooledLines, IReadOnlyList<LedgerLine> oneTimeLines, IReadOnlyList<LedgerLine> occurrenceLines, LedgerLine? maidTemplate, IReadOnlyDictionary<int, CostCode> costCodeById, int referenceYear, DateOnly rentalStart, DateOnly rentalEnd, int firstDays, int totalDays)
    {
        if (!TryGetSliceDateRange(firstSlice, out var slice1Start, out var slice1End))
            return false;

        if (!TryGetSliceDateRange(secondSlice, out var slice2Start, out var slice2End))
            return false;

        var processedLineKeys = pooledLines
            .Concat(oneTimeLines)
            .Concat(occurrenceLines)
            .Select(GetInvoiceLineKey)
            .ToHashSet(StringComparer.Ordinal);

        if (maidTemplate != null)
            processedLineKeys.Add(GetInvoiceLineKey(maidTemplate));

        foreach (var line in originalInvoice.LedgerLines.Where(l => l.Amount != 0))
        {
            if (processedLineKeys.Contains(GetInvoiceLineKey(line)))
                continue;

            costCodeById.TryGetValue(line.CostCodeId, out var costCode);
            if (IsPaymentLedgerLine(costCode))
                continue;

            if (TryParseDescriptionDateRange(line.Description, referenceYear, out var lineStart, out var lineEnd)
                && lineStart == rentalStart
                && lineEnd == rentalEnd
                && IsProrateChargeByTransactionType(costCode))
            {
                if (!TryApportionAmountByDayRatio(line.Amount, firstDays, totalDays, out var firstAmount, out var secondAmount))
                    return false;

                var firstMonthEnd = LastDayOfMonth(rentalStart);
                var secondMonthStart = FirstDayOfMonth(rentalEnd);
                var firstPeriodEnd = rentalEnd < firstMonthEnd ? rentalEnd : firstMonthEnd;
                var secondPeriodStart = rentalStart > secondMonthStart ? rentalStart : secondMonthStart;

                firstSlice.LedgerLines.Add(CreateApportionedDatedChargeLine(line, firstAmount, rentalStart, firstPeriodEnd));
                secondSlice.LedgerLines.Add(CreateApportionedDatedChargeLine(line, secondAmount, secondPeriodStart, rentalEnd));
                continue;
            }

            var effectiveLineDate = line.LedgerLineDate != default
                ? line.LedgerLineDate
                : originalInvoice.InvoiceDate;

            if (effectiveLineDate >= slice1Start && effectiveLineDate <= slice1End)
            {
                firstSlice.LedgerLines.Add(CreateApportionedFeeLine(line, line.Amount));
                continue;
            }

            if (effectiveLineDate >= slice2Start && effectiveLineDate <= slice2End)
            {
                secondSlice.LedgerLines.Add(CreateApportionedFeeLine(line, line.Amount));
                continue;
            }

            // Up-front Charge (One-Time) lines are often dated on the invoice/accounting-period
            // start, which can fall before the rental window used for slice bounds.
            if (IsOneTimeChargeByTransactionType(costCode) && effectiveLineDate < slice1Start)
            {
                firstSlice.LedgerLines.Add(CreateApportionedFeeLine(line, line.Amount));
                continue;
            }

            if (IsOneTimeChargeByTransactionType(costCode) && effectiveLineDate > slice2End)
            {
                secondSlice.LedgerLines.Add(CreateApportionedFeeLine(line, line.Amount));
                continue;
            }

            return false;
        }

        return true;
    }

    private static string GetInvoiceLineKey(LedgerLine line)
    {
        if (line.LedgerLineId != Guid.Empty)
            return line.LedgerLineId.ToString("D");

        return $"{line.LineNumber}|{line.CostCodeId}|{line.Amount:0.00}|{line.Description}|{line.LedgerLineDate:yyyy-MM-dd}";
    }

    private static bool TryResolveBilledMaidServiceOccurrenceDates(Reservation reservation, DateOnly invoicePeriodStart, DateOnly invoicePeriodEnd, DateOnly rentalStart, DateOnly rentalEnd, int originalVisitCount, out List<DateOnly> occurrenceDates)
    {
        occurrenceDates = [];

        var invoiceBounds = GetMaidServicePeriodBounds(reservation, invoicePeriodStart, invoicePeriodEnd);
        if (invoiceBounds.Start <= invoiceBounds.End)
        {
            var invoicePeriodDates = GetMaidServiceOccurrenceDates(reservation, invoiceBounds.Start, invoiceBounds.End);
            if (invoicePeriodDates.Count == originalVisitCount)
            {
                occurrenceDates = invoicePeriodDates;
                return true;
            }
        }

        var rentalBounds = GetMaidServicePeriodBounds(reservation, rentalStart, rentalEnd);
        if (rentalBounds.Start > rentalBounds.End)
            return originalVisitCount == 0;

        var rentalPeriodDates = GetMaidServiceOccurrenceDates(reservation, rentalBounds.Start, rentalBounds.End);
        if (rentalPeriodDates.Count != originalVisitCount)
            return false;

        occurrenceDates = rentalPeriodDates;
        return true;
    }

    private static (DateOnly Start, DateOnly End) GetMaidServicePeriodBounds(Reservation reservation, DateOnly periodStart, DateOnly periodEnd)
    {
        var startDate = reservation.MaidStartDate > periodStart ? reservation.MaidStartDate : periodStart;
        var billingDepartureDate = ReservationBillingDates.ResolveBillingDepartureDate(reservation);
        var endDate = periodEnd > billingDepartureDate.AddDays(-7) ? billingDepartureDate : periodEnd;
        return (startDate, endDate);
    }

    private static bool IsFirstInvoiceRentAccountFee(string? description)
    {
        var text = description?.Trim() ?? string.Empty;
        return text.Equals("Application Fee", StringComparison.OrdinalIgnoreCase)
            || text.Equals("Administrative Fee", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ShouldAssignDepartureFeeToSecondPeriod(LedgerLine line, Reservation reservation, int departureFeeCostCodeId)
        => reservation.ReservationType == ReservationType.Platform
            && departureFeeCostCodeId > 0
            && line.CostCodeId == departureFeeCostCodeId;

    private static IEnumerable<LedgerLine> GetOneTimeFeeLines(Invoice originalInvoice, Reservation reservation, IReadOnlyDictionary<int, CostCode> costCodeById, int departureFeeCostCodeId)
    {
        var occurrenceExtraDescriptions = reservation.ExtraFeeLines
            .Where(f => IsOccurrenceFrequency(f.FeeFrequency) || f.FeeFrequency == FrequencyType.NA)
            .Select(f => f.FeeDescription)
            .ToHashSet(StringComparer.Ordinal);

        var referenceYear = originalInvoice.AccountingPeriod != default
            ? originalInvoice.AccountingPeriod.Year
            : originalInvoice.InvoiceDate.Year;

        foreach (var line in originalInvoice.LedgerLines.Where(l => l.Amount != 0))
        {
            // Rental fee lines are apportioned in the day-ratio pool, not here. SDW is not one-time:
            // SecurityDepositWaiver lines are picked up by GetProrateChargeLinesByTransactionType.
            if (TryParseRentalFeeDateRange(line.Description, referenceYear, out _, out _))
                continue;

            if (line.Description.StartsWith("Maid Service", StringComparison.Ordinal))
                continue;

            if (IsFirstInvoiceRentAccountFee(line.Description))
            {
                yield return line;
                continue;
            }

            if (occurrenceExtraDescriptions.Contains(line.Description))
                continue;

            costCodeById.TryGetValue(line.CostCodeId, out var costCode);
            // Security Deposit is always first-period. Departure Fee stays in this path so Platform
            // reservations can target the last stay month. Other Charge (One-Time) lines use ledger date.
            if (costCode?.TransactionType == TransactionType.SecurityDeposit)
                yield return line;
            else if (IsOneTimeChargeByTransactionType(costCode)
                && departureFeeCostCodeId > 0
                && line.CostCodeId == departureFeeCostCodeId)
                yield return line;
        }
    }

    private static bool TryGetCrossMonthApportionmentDays(LedgerLine originalRental, int referenceYear, Reservation reservation, out int firstDays, out int totalDays)
    {
        firstDays = 0;
        totalDays = 0;

        if (!TryParseRentalFeeDateRange(originalRental.Description, referenceYear, out var rentalStart, out var rentalEnd))
            return false;

        if (rentalStart.Year == rentalEnd.Year && rentalStart.Month == rentalEnd.Month)
            return false;

        totalDays = CountInclusiveDays(rentalStart, rentalEnd);
        if (totalDays <= 0)
            return false;

        var firstMonthEnd = LastDayOfMonth(rentalStart);
        var firstPeriodEnd = rentalEnd < firstMonthEnd ? rentalEnd : firstMonthEnd;
        firstDays = CountInclusiveDays(rentalStart, firstPeriodEnd);

        return firstDays > 0 && firstDays <= totalDays;
    }

    private static bool TryApportionAmountByDayRatio(decimal originalAmount, int firstDays, int totalDays, out decimal firstAmount, out decimal secondAmount)
    {
        firstAmount = 0;
        secondAmount = 0;

        if (totalDays <= 0 || firstDays < 0 || firstDays > totalDays)
            return false;

        var dailyRate = originalAmount / totalDays;
        firstAmount = Math.Round(dailyRate * firstDays, 2, MidpointRounding.AwayFromZero);
        secondAmount = originalAmount - firstAmount;
        return true;
    }

    private static bool IsCrossMonthRentalLine(LedgerLine line, int referenceYear)
    {
        if (!TryParseRentalFeeDateRange(line.Description, referenceYear, out var rentalStart, out var rentalEnd))
            return false;

        return rentalStart.Year != rentalEnd.Year || rentalStart.Month != rentalEnd.Month;
    }

    private static bool IsDepartureMonthYear(DateOnly date, DateOnly departureDate)
        => date.Year == departureDate.Year && date.Month == departureDate.Month;

    private static bool IsLastDayOfMonth(DateOnly date)
        => date == LastDayOfMonth(date);

    private static void RemoveMaidServiceLines(Invoice slice)
        => slice.LedgerLines.RemoveAll(l => l.Amount != 0 && l.Description.StartsWith("Maid Service", StringComparison.Ordinal));

    /// <summary>The line's visit count: its Quantity on Visit lines, else the count in an older "Maid Service (N times)" description.</summary>
    private static bool TryGetMaidServiceVisitCount(LedgerLine line, out int visitCount)
    {
        if (line.Unit == LedgerLineUnit.Visit && line.Quantity > 0)
        {
            visitCount = (int)line.Quantity;
            return true;
        }

        return TryParseMaidServiceVisitCount(line.Description, out visitCount);
    }

    private static bool TryParseMaidServiceVisitCount(string description, out int visitCount)
    {
        visitCount = 0;
        var open = description.IndexOf('(');
        var close = description.IndexOf(" times)", StringComparison.Ordinal);
        if (open < 0 || close <= open)
            return false;

        return int.TryParse(description.AsSpan(open + 1, close - open - 1), out visitCount);
    }

    private static LedgerLine CreateApportionedDatedChargeLine(LedgerLine template, decimal amount, DateOnly start, DateOnly end)
        => new()
        {
            LedgerLineId = template.LedgerLineId,
            InvoiceId = template.InvoiceId,
            LineNumber = template.LineNumber,
            ReservationId = template.ReservationId,
            CostCodeId = template.CostCodeId,
            Amount = amount,
            Description = ReplaceDescriptionDateRange(template.Description, start, end),
            LedgerLineDate = template.LedgerLineDate,
            CreatedOn = template.CreatedOn,
            CreatedBy = template.CreatedBy,
            ModifiedOn = template.ModifiedOn,
            ModifiedBy = template.ModifiedBy
        };

    private static string ReplaceDescriptionDateRange(string? description, DateOnly start, DateOnly end)
    {
        var replacement = $"({start:MM'/'dd}-{end:MM'/'dd})";
        if (string.IsNullOrWhiteSpace(description))
            return replacement;

        var match = DescriptionPeriodRegex.Match(description);
        if (!match.Success)
            return description;

        return string.Concat(description.AsSpan(0, match.Index), replacement, description.AsSpan(match.Index + match.Length));
    }

    private static LedgerLine CreateApportionedFeeLine(LedgerLine template, decimal amount)
        => new()
        {
            LedgerLineId = template.LedgerLineId,
            InvoiceId = template.InvoiceId,
            LineNumber = template.LineNumber,
            ReservationId = template.ReservationId,
            CostCodeId = template.CostCodeId,
            Amount = amount,
            Description = template.Description,
            LedgerLineDate = template.LedgerLineDate,
            CreatedOn = template.CreatedOn,
            CreatedBy = template.CreatedBy,
            ModifiedOn = template.ModifiedOn,
            ModifiedBy = template.ModifiedBy
        };

    private static LedgerLine CreateApportionedMaidServiceLine(LedgerLine template, int visitCount, decimal feePerVisit)
        => new()
        {
            LedgerLineId = template.LedgerLineId,
            InvoiceId = template.InvoiceId,
            LineNumber = template.LineNumber,
            ReservationId = template.ReservationId,
            CostCodeId = template.CostCodeId,
            Amount = visitCount * feePerVisit,
            // Visit lines carry the count in Quantity; older lines keep their "(N times)" wording.
            Description = template.Unit == LedgerLineUnit.Visit ? template.Description : $"Maid Service ({visitCount} times)",
            Quantity = visitCount,
            Unit = LedgerLineUnit.Visit,
            Rate = feePerVisit,
            LedgerLineDate = template.LedgerLineDate,
            CreatedOn = template.CreatedOn,
            CreatedBy = template.CreatedBy,
            ModifiedOn = template.ModifiedOn,
            ModifiedBy = template.ModifiedBy
        };

    private static bool TryCreateCrossPeriodInvoiceSlices(Invoice source, out Invoice firstPeriodInvoice, out Invoice secondPeriodInvoice)
    {
        firstPeriodInvoice = null!;
        secondPeriodInvoice = null!;

        if (!TryResolveCrossPeriodBounds(source, out var slice1Start, out var slice1End, out var slice2Start, out var slice2End))
            return false;

        var slice1AccountingPeriod = FirstDayOfMonth(slice1Start);
        var slice2AccountingPeriod = FirstDayOfMonth(slice2Start);

        firstPeriodInvoice = CloneInvoiceForCrossPeriodSlice(source, slice1Start, slice1End, slice1AccountingPeriod);
        secondPeriodInvoice = CloneInvoiceForCrossPeriodSlice(source, slice2Start, slice2End, slice2AccountingPeriod);
        return true;
    }

    private static bool TryResolveCrossPeriodBounds(Invoice invoice, out DateOnly slice1Start, out DateOnly slice1End, out DateOnly slice2Start, out DateOnly slice2End)
    {
        slice1Start = default;
        slice1End = default;
        slice2Start = default;
        slice2End = default;

        if (!TryGetPrimaryCrossMonthRentalDateRange(invoice, out var rentalStart, out var rentalEnd))
            return false;

        var firstMonthEnd = LastDayOfMonth(rentalStart);
        var secondMonthStart = FirstDayOfMonth(rentalEnd);

        slice1Start = rentalStart;
        slice1End = rentalEnd < firstMonthEnd ? rentalEnd : firstMonthEnd;
        slice2Start = rentalStart > secondMonthStart ? rentalStart : secondMonthStart;
        slice2End = rentalEnd;

        return slice1Start <= slice1End && slice2Start <= slice2End;
    }

    private static bool TryGetSliceDateRange(Invoice sliceInvoice, out DateOnly periodStart, out DateOnly periodEnd)
    {
        if (TryParseInvoicePeriod(sliceInvoice.InvoicePeriod, out periodStart, out periodEnd))
            return true;

        periodStart = default;
        periodEnd = default;
        return false;
    }

    private static Invoice CloneInvoiceForCrossPeriodSlice(Invoice source, DateOnly periodStart, DateOnly periodEnd, DateOnly accountingPeriod)
    {
        return new Invoice
        {
            InvoiceId = source.InvoiceId,
            OrganizationId = source.OrganizationId,
            OfficeId = source.OfficeId,
            OfficeName = source.OfficeName,
            InvoiceCode = source.InvoiceCode,
            ReservationId = source.ReservationId,
            ReservationCode = source.ReservationCode,
            PropertyId = source.PropertyId,
            PropertyCode = source.PropertyCode,
            ContactId = source.ContactId,
            ContactName = source.ContactName,
            ResponsibleParty = source.ResponsibleParty,
            InvoiceDate = source.InvoiceDate,
            DueDate = source.DueDate,
            AccountingPeriod = accountingPeriod,
            InvoicePeriod = FormatInvoicePeriod(periodStart, periodEnd),
            TotalAmount = 0,
            PaidAmount = source.PaidAmount,
            Notes = source.Notes,
            InvoiceKindId = source.InvoiceKindId,
            IsActive = source.IsActive,
            LedgerLines = new List<LedgerLine>(),
            CreatedOn = source.CreatedOn,
            CreatedBy = source.CreatedBy,
            ModifiedOn = source.ModifiedOn,
            ModifiedBy = source.ModifiedBy
        };
    }

    private static string FormatInvoicePeriod(DateOnly periodStart, DateOnly periodEnd)
        => $"{periodStart:MM'/'dd'/'yyyy} - {periodEnd:MM'/'dd'/'yyyy}";

    private static DateOnly FirstDayOfMonth(DateOnly date)
        => new(date.Year, date.Month, 1);

    private static DateOnly LastDayOfMonth(DateOnly date)
        => new(date.Year, date.Month, DateTime.DaysInMonth(date.Year, date.Month));
    #endregion
}
