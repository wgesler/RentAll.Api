using RentAll.Domain.Models;
using System.Text.RegularExpressions;
using EntityCodeFormatting = RentAll.Domain.Helpers.EntityCodeFormatting;

namespace RentAll.Domain.Managers;

public partial class AccountingManager
{
    private static readonly Regex DocumentSourceCodePattern = new(@"\b(?:WO-[A-Za-z0-9-]+|R-\d+(?:-\d+)*|RC-[A-Za-z0-9-]+|TR-[A-Za-z0-9-]+|DP-[A-Za-z0-9-]+)\b", RegexOptions.Compiled);
    private static readonly Regex InvoiceSourceCodePattern = new(@"\bR-\d+-\d+\b", RegexOptions.Compiled);
    private static readonly Regex OwnerStartingBalanceMemoPattern = new(@": Owner: BAL-\d{2}-\d{4}$", RegexOptions.Compiled);
    private static readonly Regex OfficeOpeningBalanceSheetMemoPattern = new(@"^Opening Balance Sheet\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex OwnerExpectedRentMemoPattern = new(@"^R-\d+-\d+: Owner: Expected: .+$", RegexOptions.Compiled);
    private static readonly Regex OwnerActualRentMemoPattern = new(@"^R-\d+-\d+: Owner: Actual: .+$", RegexOptions.Compiled);
    private static readonly Regex SecurityDepositActualMemoPattern = new(@"^R-\d+-\d+: Security Deposit Actual: .+$", RegexOptions.Compiled);
    private static readonly Regex SecurityDepositWaiverActualMemoPattern = new(@"^R-\d+-\d+: Security Deposit Waiver Actual: .+$", RegexOptions.Compiled);
    private static readonly Regex FeesActualMemoPattern = new(@"^R-\d+-\d+: Fees Actual: .+$", RegexOptions.Compiled);
    private static readonly Regex OwnerPaymentMemoPattern = new(@"^R-\d+-\d+: Owner: Payment: .+$", RegexOptions.Compiled);
    private static readonly Regex LegacyOwnerStatementPaymentMemoPattern = new(@"^Owner'?s?\s+Payments?\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex OwnerBillMemoPattern = new(@"^RC-[^:]+: Owner: .+$", RegexOptions.Compiled);
    private static readonly Regex OwnerWorkOrderMemoPattern = new(@"^WO-[^:]+: Owner: .+$", RegexOptions.Compiled);
    private static readonly Regex OwnerGrossPercentFeeMemoPattern = new(@"\(\d+(\.\d+)?%\)$", RegexOptions.Compiled);
    // The first service date range in a description, for example the (04/01-04/30) of Rental Fee (04/01-04/30) (ACH - 04/05-05/04).
    private static readonly Regex ServiceDatesPattern = new(@"\(\d{1,2}/\d{1,2}(?:/\d{2,4})?\s*-\s*\d{1,2}/\d{1,2}(?:/\d{2,4})?\)", RegexOptions.Compiled);
    private static readonly Regex TrailingParenPattern = new(@"^(.*) \(([^)]+)\)$", RegexOptions.Compiled);

    #region Invoice Memo

    // Example: R-001053-001: Rental Fee (04/01-04/30)
    public static string BuildInvoiceMemo(string invoiceCode, string description)
    {
        if (string.IsNullOrWhiteSpace(invoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoiceCode));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.", nameof(description));

        return $"{invoiceCode.Trim()}: {description.Trim()}";
    }

    // Example: R-001053-001: Rental Fee (04/01-04/30)
    public static string BuildInvoiceChargeLineMemo(string invoiceCode, string lineDescription)
    {
        if (string.IsNullOrWhiteSpace(invoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoiceCode));
        if (string.IsNullOrWhiteSpace(lineDescription))
            throw new ArgumentException("Line description is required.", nameof(lineDescription));

        return $"{invoiceCode.Trim()}: {lineDescription.Trim()}";
    }

    public static string BuildInvoiceChargeLineMemo(Invoice invoice, LedgerLine line)
    {
        if (string.IsNullOrWhiteSpace(invoice.InvoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoice));
        if (string.IsNullOrWhiteSpace(line.Description))
            throw new ArgumentException("Line description is required.", nameof(line));

        return $"{invoice.InvoiceCode.Trim()}: {line.Description.Trim()}";
    }

    // Example (one invoice): R-001053-001: Payment: Check #123
    // Example (multi): R-000008-005: R-000008-006: R-000008-008: Payment: Check #123
    public static string BuildInvoicePaymentMemo(string invoiceCode, string ledgerLineDescription)
    {
        if (string.IsNullOrWhiteSpace(invoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoiceCode));
        if (string.IsNullOrWhiteSpace(ledgerLineDescription))
            throw new ArgumentException("Ledger line description is required.", nameof(ledgerLineDescription));

        return BuildInvoicePaymentMemo(new[] { invoiceCode }, ledgerLineDescription);
    }

    public static string BuildInvoicePaymentMemo(IEnumerable<string> invoiceCodes, string? paymentOrLedgerDescription)
    {
        if (invoiceCodes == null)
            throw new ArgumentNullException(nameof(invoiceCodes));

        var codes = new List<string>();
        foreach (var invoiceCode in invoiceCodes)
        {
            var trimmed = (invoiceCode ?? string.Empty).Trim();
            if (trimmed.Length == 0)
                continue;

            if (codes.Any(existing => string.Equals(existing, trimmed, StringComparison.OrdinalIgnoreCase)))
                continue;

            codes.Add(trimmed);
        }

        if (codes.Count == 0)
            throw new ArgumentException("At least one invoice code is required.", nameof(invoiceCodes));

        var paymentTail = ResolveConsolidatedPaymentDescriptionTail(paymentOrLedgerDescription);
        if (codes.Count == 1 && paymentTail.Length == 0)
            return codes[0];

        if (codes.Count == 1)
            return $"{codes[0]}: Payment: {paymentTail}";

        return $"{string.Join(": ", codes)}: Payment: {paymentTail}";
    }

    /// <summary>
    /// Keeps the user-entered payment text; strips a leading invoice memo prefix when re-building consolidated UF memos.
    /// </summary>
    public static string ResolveConsolidatedPaymentDescriptionTail(string? paymentDescription)
    {
        var raw = (paymentDescription ?? string.Empty).Trim();
        if (raw.Length == 0)
            return raw;

        var paymentSectionIndex = raw.IndexOf(": Payment:", StringComparison.Ordinal);
        if (paymentSectionIndex >= 0)
            return raw[(paymentSectionIndex + ": Payment:".Length)..].Trim();

        if (raw.StartsWith("Payment:", StringComparison.OrdinalIgnoreCase))
            return raw["Payment:".Length..].Trim();

        return raw;
    }

    // Example: R-001053-001: Payment: Check #123
    public static JournalEntryMemoMatch MatchPaymentMemo(string? journalMemo, string? lineMemo = null)
        => MatchPaymentMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchPaymentMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedMemo) || !normalizedMemo.Contains(": Payment:", StringComparison.Ordinal))
            return JournalEntryMemoMatch.None;

        var paymentParts = normalizedMemo.Split(": Payment:", 2, StringSplitOptions.None);
        var sourceCodes = ParsePaymentMemoInvoiceSourceCodesFromPrefix(paymentParts[0].Trim());
        var detail = paymentParts.Length > 1 ? paymentParts[1].Trim() : string.Empty;
        var sourceCode = sourceCodes.Count switch
        {
            0 => paymentParts[0].Trim(),
            1 => sourceCodes[0],
            _ => string.Empty
        };

        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.Payment,
            SourceCode = sourceCode,
            SourceCodes = sourceCodes,
            Detail = detail
        };
    }

    /// <summary>True when <paramref name="paymentMemo"/> is a payment memo that includes <paramref name="invoiceSourceCode"/>.</summary>
    public static bool PaymentMemoMatchesInvoiceSourceCode(string? paymentMemo, string? invoiceSourceCode)
    {
        if (string.IsNullOrWhiteSpace(invoiceSourceCode))
            return false;

        var paymentMemoMatch = MatchPaymentMemo(paymentMemo);
        if (paymentMemoMatch.IsMatch)
        {
            foreach (var code in paymentMemoMatch.SourceCodes)
            {
                if (EntityCodeFormatting.CodesMatch(code, invoiceSourceCode))
                    return true;
            }

            if (!string.IsNullOrWhiteSpace(paymentMemoMatch.SourceCode)
                && EntityCodeFormatting.CodesMatch(paymentMemoMatch.SourceCode, invoiceSourceCode))
            {
                return true;
            }

            return false;
        }

        return TryParseInvoiceSourceCodeFromMemo(paymentMemo, out var parsed)
            && EntityCodeFormatting.CodesMatch(parsed, invoiceSourceCode);
    }

    private static IReadOnlyList<string> ParsePaymentMemoInvoiceSourceCodesFromPrefix(string prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
            return Array.Empty<string>();

        var trimmedPrefix = prefix.Trim();
        var segments = trimmedPrefix.Split(": ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var codes = new List<string>();
        foreach (var segment in segments)
        {
            if (!InvoiceSourceCodePattern.IsMatch(segment))
                break;

            codes.Add(segment);
        }

        if (codes.Count == 0 && InvoiceSourceCodePattern.IsMatch(trimmedPrefix))
            codes.Add(trimmedPrefix);

        return codes;
    }

    // Example: R-001053-001: Prepayment: Check #123
    public static string BuildInvoicePrePaymentMemo(string invoiceCode, string ledgerLineDescription)
    {
        if (string.IsNullOrWhiteSpace(invoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoiceCode));
        if (string.IsNullOrWhiteSpace(ledgerLineDescription))
            throw new ArgumentException("Ledger line description is required.", nameof(ledgerLineDescription));

        return $"{invoiceCode.Trim()}: Prepayment: {ledgerLineDescription.Trim()}";
    }

    // Example: R-001053-001: Prepayment: Check #123
    public static JournalEntryMemoMatch MatchPrePaymentMemo(string? journalMemo, string? lineMemo = null)
        => MatchPrePaymentMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchPrePaymentMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedMemo) || !normalizedMemo.Contains(": Prepayment:", StringComparison.Ordinal))
            return JournalEntryMemoMatch.None;

        var parts = normalizedMemo.Split(": Prepayment:", 2, StringSplitOptions.None);
        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.PrePayment,
            SourceCode = parts[0].Trim(),
            Detail = parts.Length > 1 ? parts[1].Trim() : string.Empty
        };
    }

    // Example: R-001053-001: Accounts Receivable
    public static string BuildAccountsReceivableMemo(string invoiceCode)
    {
        if (string.IsNullOrWhiteSpace(invoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoiceCode));

        return $"{invoiceCode.Trim()}: Accounts Receivable";
    }

    // Example: R-001053-001: Accounts Receivable
    public static JournalEntryMemoMatch MatchAccountsReceivableMemo(string? journalMemo, string? lineMemo = null)
        => MatchAccountsReceivableMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchAccountsReceivableMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (!normalizedMemo.EndsWith(": Accounts Receivable", StringComparison.Ordinal))
            return JournalEntryMemoMatch.None;

        var sourceCode = normalizedMemo[..^": Accounts Receivable".Length].Trim();
        if (string.IsNullOrWhiteSpace(sourceCode))
            return JournalEntryMemoMatch.None;

        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.AccountsReceivable,
            SourceCode = sourceCode,
            Detail = normalizedMemo
        };
    }

    #endregion

    #region Owner Memo

    // Example: R-001053-001: Owner: Expected: Rental Fee (04/01-04/30)
    public static string BuildOwnerExpectedRentMemo(Invoice invoice)
    {
        if (!TryGetInvoiceRentalLedgerLine(invoice, out var rentalLine))
            throw new InvalidOperationException("Invoice rental ledger line is required to build owner expected rent memo.");

        if (string.IsNullOrWhiteSpace(invoice.InvoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoice));

        if (string.IsNullOrWhiteSpace(rentalLine.Description))
            throw new ArgumentException("Rental ledger line description is required.");

        return $"{invoice.InvoiceCode.Trim()}: Owner: Expected: {rentalLine.Description.Trim()}";
    }

    // Example: R-000000173-001: Owner: Expected: Pet Fee (12%)
    public static string BuildOwnerGrossFeeMemo(string invoiceCode, string lineDescription, decimal officePercent, bool isActual)
    {
        if (string.IsNullOrWhiteSpace(invoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoiceCode));

        var description = string.IsNullOrWhiteSpace(lineDescription) ? "Fee" : lineDescription.Trim();
        var kind = isActual ? "Actual" : "Expected";
        var percentText = officePercent.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        return $"{invoiceCode.Trim()}: Owner: {kind}: {description} ({percentText}%)";
    }

    // Example: R-000000421-001: Owner: Management Fee
    public static string BuildOwnerManagementFeeMemo(Invoice invoice)
    {
        if (string.IsNullOrWhiteSpace(invoice.InvoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoice));

        return $"{invoice.InvoiceCode.Trim()}: Owner: Management Fee";
    }

    public static bool IsOwnerManagementFeeMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        return normalizedMemo.Contains(": Owner: Management Fee", StringComparison.Ordinal);
    }

    public static bool IsOwnerGrossPercentFeeMemo(string? memo)
    {
        var detail = StripOwnerMemoPrefixForDisplay(memo);
        return OwnerGrossPercentFeeMemoPattern.IsMatch(detail);
    }

    // Example: R-001053-001: Owner: Expected: Rental Fee (04/01-04/30)
    public static JournalEntryMemoMatch MatchOwnerExpectedRentMemo(string? journalMemo, string? lineMemo = null)
        => MatchOwnerExpectedRentMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchOwnerExpectedRentMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (!OwnerExpectedRentMemoPattern.IsMatch(normalizedMemo))
            return JournalEntryMemoMatch.None;

        var parts = normalizedMemo.Split(": Owner: Expected: ", 2, StringSplitOptions.None);
        _ = TryParseInvoiceSourceCodeFromMemo(normalizedMemo, out var invoiceSourceCode);
        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.OwnerRent,
            SourceCode = invoiceSourceCode,
            Detail = parts.Length > 1 ? parts[1].Trim() : string.Empty
        };
    }

    // Example: R-001053-001: Owner: Actual: Rental Fee (04/01-04/30)
    public static string BuildOwnerActualRentMemo(Invoice invoice)
    {
        if (!TryGetInvoiceRentalLedgerLine(invoice, out var rentalLine))
            throw new InvalidOperationException("Invoice rental ledger line is required to build owner actual rent memo.");

        if (string.IsNullOrWhiteSpace(invoice.InvoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoice));

        if (string.IsNullOrWhiteSpace(rentalLine.Description))
            throw new ArgumentException("Rental ledger line description is required.");

        return $"{invoice.InvoiceCode.Trim()}: Owner: Actual: {rentalLine.Description.Trim()}";
    }

    // Example: R-001053-001: Owner: Actual: Rental Fee (04/01-04/30) (Check #1234)
    public static string BuildOwnerActualRentMemo(Invoice invoice, LedgerLine paymentLedgerLine)
    {
        var memo = BuildOwnerActualRentMemo(invoice);
        if (paymentLedgerLine == null || string.IsNullOrWhiteSpace(paymentLedgerLine.Description))
            return memo;

        return $"{memo} ({paymentLedgerLine.Description.Trim()})";
    }

    // Example: R-001053-001: Owner: Actual: Rental Fee (04/01-04/30)
    public static JournalEntryMemoMatch MatchOwnerActualRentMemo(string? journalMemo, string? lineMemo = null)
        => MatchOwnerActualRentMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchOwnerActualRentMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (!OwnerActualRentMemoPattern.IsMatch(normalizedMemo))
            return JournalEntryMemoMatch.None;

        var parts = normalizedMemo.Split(": Owner: Actual: ", 2, StringSplitOptions.None);
        _ = TryParseInvoiceSourceCodeFromMemo(normalizedMemo, out var invoiceSourceCode);
        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.OwnerRentActual,
            SourceCode = invoiceSourceCode,
            Detail = parts.Length > 1 ? parts[1].Trim() : string.Empty
        };
    }

    // Example: R-001053-001: Security Deposit Actual: Security Deposit
    public static string BuildSecurityDepositActualMemo(Invoice invoice, LedgerLine securityDepositLine)
    {
        if (string.IsNullOrWhiteSpace(invoice.InvoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoice));
        if (string.IsNullOrWhiteSpace(securityDepositLine.Description))
            throw new ArgumentException("Security deposit ledger line description is required.", nameof(securityDepositLine));

        return $"{invoice.InvoiceCode.Trim()}: Security Deposit Actual: {securityDepositLine.Description.Trim()}";
    }

    // Example: R-001053-001: Security Deposit Actual: Security Deposit (Check #1234)
    public static string BuildSecurityDepositActualMemo(Invoice invoice, LedgerLine securityDepositLine, LedgerLine paymentLedgerLine)
    {
        var memo = BuildSecurityDepositActualMemo(invoice, securityDepositLine);
        if (paymentLedgerLine == null || string.IsNullOrWhiteSpace(paymentLedgerLine.Description))
            return memo;

        return $"{memo} ({paymentLedgerLine.Description.Trim()})";
    }

    // Example: R-001053-001: Security Deposit Waiver Actual: Security Deposit Waiver
    public static string BuildSecurityDepositWaiverActualMemo(Invoice invoice, LedgerLine securityDepositWaiverLine)
    {
        if (string.IsNullOrWhiteSpace(invoice.InvoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoice));
        if (string.IsNullOrWhiteSpace(securityDepositWaiverLine.Description))
            throw new ArgumentException("Security deposit waiver ledger line description is required.", nameof(securityDepositWaiverLine));

        return $"{invoice.InvoiceCode.Trim()}: Security Deposit Waiver Actual: {securityDepositWaiverLine.Description.Trim()}";
    }

    // Example: R-001053-001: Security Deposit Waiver Actual: Security Deposit Waiver (Check #1234)
    public static string BuildSecurityDepositWaiverActualMemo(Invoice invoice, LedgerLine securityDepositWaiverLine, LedgerLine paymentLedgerLine)
    {
        var memo = BuildSecurityDepositWaiverActualMemo(invoice, securityDepositWaiverLine);
        if (paymentLedgerLine == null || string.IsNullOrWhiteSpace(paymentLedgerLine.Description))
            return memo;

        return $"{memo} ({paymentLedgerLine.Description.Trim()})";
    }

    public static JournalEntryMemoMatch MatchSecurityDepositActualMemo(string? journalMemo, string? lineMemo = null)
        => MatchSecurityDepositActualMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchSecurityDepositActualMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (!SecurityDepositActualMemoPattern.IsMatch(normalizedMemo))
            return JournalEntryMemoMatch.None;

        var parts = normalizedMemo.Split(": Security Deposit Actual: ", 2, StringSplitOptions.None);
        _ = TryParseInvoiceSourceCodeFromMemo(normalizedMemo, out var invoiceSourceCode);
        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.Invoice,
            SourceCode = invoiceSourceCode,
            Detail = parts.Length > 1 ? parts[1].Trim() : string.Empty
        };
    }

    public static JournalEntryMemoMatch MatchSecurityDepositWaiverActualMemo(string? journalMemo, string? lineMemo = null)
        => MatchSecurityDepositWaiverActualMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchSecurityDepositWaiverActualMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (!SecurityDepositWaiverActualMemoPattern.IsMatch(normalizedMemo))
            return JournalEntryMemoMatch.None;

        var parts = normalizedMemo.Split(": Security Deposit Waiver Actual: ", 2, StringSplitOptions.None);
        _ = TryParseInvoiceSourceCodeFromMemo(normalizedMemo, out var invoiceSourceCode);
        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.Invoice,
            SourceCode = invoiceSourceCode,
            Detail = parts.Length > 1 ? parts[1].Trim() : string.Empty
        };
    }

    // Example: R-001053-001: Fees Actual: Fees
    public static string BuildFeesActualMemo(Invoice invoice)
    {
        if (string.IsNullOrWhiteSpace(invoice.InvoiceCode))
            throw new ArgumentException("Invoice code is required.", nameof(invoice));

        return $"{invoice.InvoiceCode.Trim()}: Fees Actual: Fees";
    }

    // Example: R-001053-001: Fees Actual: Fees (Check #1234)
    public static string BuildFeesActualMemo(Invoice invoice, LedgerLine paymentLedgerLine)
    {
        var memo = BuildFeesActualMemo(invoice);
        if (paymentLedgerLine == null || string.IsNullOrWhiteSpace(paymentLedgerLine.Description))
            return memo;

        return $"{memo} ({paymentLedgerLine.Description.Trim()})";
    }

    public static JournalEntryMemoMatch MatchFeesActualMemo(string? journalMemo, string? lineMemo = null)
        => MatchFeesActualMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchFeesActualMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (!FeesActualMemoPattern.IsMatch(normalizedMemo))
            return JournalEntryMemoMatch.None;

        var parts = normalizedMemo.Split(": Fees Actual: ", 2, StringSplitOptions.None);
        _ = TryParseInvoiceSourceCodeFromMemo(normalizedMemo, out var invoiceSourceCode);
        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.Invoice,
            SourceCode = invoiceSourceCode,
            Detail = parts.Length > 1 ? parts[1].Trim() : string.Empty
        };
    }

    // Example: R-001053-001: Owner: Payment: Check #1234
    public static JournalEntryMemoMatch MatchOwnerPaymentMemo(string? journalMemo, string? lineMemo = null)
        => MatchOwnerPaymentMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchOwnerPaymentMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (!OwnerPaymentMemoPattern.IsMatch(normalizedMemo))
            return JournalEntryMemoMatch.None;

        var parts = normalizedMemo.Split(": Owner: Payment: ", 2, StringSplitOptions.None);
        _ = TryParseInvoiceSourceCodeFromMemo(normalizedMemo, out var invoiceSourceCode);
        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.OwnerPayment,
            SourceCode = invoiceSourceCode,
            Detail = parts.Length > 1 ? parts[1].Trim() : string.Empty
        };
    }

    public static bool IsOwnerPaymentRecapMemo(string? journalMemo, string? lineMemo = null)
        => IsOwnerPaymentRecapMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static bool IsOwnerPaymentRecapMemo(string? memo)
    {
        if (MatchOwnerPaymentMemo(memo).IsMatch)
            return true;

        var normalizedMemo = (memo ?? string.Empty).Trim();
        return normalizedMemo.Contains(": Owner: Payment:", StringComparison.Ordinal);
    }

    public static bool IsLegacyOwnerStatementPaymentMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedMemo))
            return false;

        return LegacyOwnerStatementPaymentMemoPattern.IsMatch(normalizedMemo);
    }

    // Example: RC-000123: Owner: City of Littleton - Water
    public static string BuildOwnerBillMemo(string receiptCode, string description)
    {
        if (string.IsNullOrWhiteSpace(receiptCode))
            throw new ArgumentException("Receipt code is required.", nameof(receiptCode));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.", nameof(description));

        return $"{receiptCode.Trim()}: Owner: {description.Trim()}";
    }

    // Example: RC-000123: Owner: Utility: City of Littleton - Water
    public static string BuildOwnerUtilityMemo(string receiptCode, string description)
    {
        if (string.IsNullOrWhiteSpace(receiptCode))
            throw new ArgumentException("Receipt code is required.", nameof(receiptCode));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.", nameof(description));

        return $"{receiptCode.Trim()}: Owner: Utility: {description.Trim()}";
    }

    // Example: RC-000123: Owner: City of Littleton - Water
    public static JournalEntryMemoMatch MatchOwnerBillMemo(string? journalMemo, string? lineMemo = null)
        => MatchOwnerBillMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchOwnerBillMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (!OwnerBillMemoPattern.IsMatch(normalizedMemo))
            return JournalEntryMemoMatch.None;

        var parts = normalizedMemo.Split(": Owner: ", 2, StringSplitOptions.None);
        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.OwnerBill,
            SourceCode = parts[0].Trim(),
            Detail = parts.Length > 1 ? parts[1].Trim() : string.Empty
        };
    }

    // Example: WO-123: Owner: HVAC Repair
    public static string BuildOwnerWorkOrderMemo(string workOrderCode, string description)
    {
        if (string.IsNullOrWhiteSpace(workOrderCode))
            throw new ArgumentException("Work order code is required.", nameof(workOrderCode));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.", nameof(description));

        return $"{workOrderCode.Trim()}: Owner: {description.Trim()}";
    }

    // Example: WO-123: Owner: HVAC Repair
    public static JournalEntryMemoMatch MatchOwnerWorkOrderMemo(string? journalMemo, string? lineMemo = null)
        => MatchOwnerWorkOrderMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchOwnerWorkOrderMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (!OwnerWorkOrderMemoPattern.IsMatch(normalizedMemo))
            return JournalEntryMemoMatch.None;

        var parts = normalizedMemo.Split(": Owner: ", 2, StringSplitOptions.None);
        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.OwnerWorkOrder,
            SourceCode = parts[0].Trim(),
            Detail = parts.Length > 1 ? parts[1].Trim() : string.Empty
        };
    }

    public static JournalEntryMemoMatch MatchOwnerStartingBalanceMemo(string? journalMemo, string? lineMemo = null)
        => MatchOwnerStartingBalanceMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchOwnerStartingBalanceMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (!OwnerStartingBalanceMemoPattern.IsMatch(normalizedMemo))
            return JournalEntryMemoMatch.None;

        var parts = normalizedMemo.Split(": Owner: ", 2, StringSplitOptions.None);
        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.OwnerStartingBalance,
            SourceCode = parts[0].Trim(),
            Detail = parts.Length > 1 ? parts[1].Trim() : string.Empty
        };
    }

    // Example: Opening Balance Sheet - May 31 2026
    public static JournalEntryMemoMatch MatchOfficeOpeningBalanceSheetMemo(string? journalMemo, string? lineMemo = null)
        => MatchOfficeOpeningBalanceSheetMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchOfficeOpeningBalanceSheetMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (!OfficeOpeningBalanceSheetMemoPattern.IsMatch(normalizedMemo))
            return JournalEntryMemoMatch.None;

        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.OfficeOpeningBalanceSheet,
            Detail = normalizedMemo
        };
    }

    // Example: BAR505: Owner: Monthly Linen & Towel
    public static string BuildOwnerLinenAndTowelMemo(string propertyCode, bool isMonthly)
    {
        if (string.IsNullOrWhiteSpace(propertyCode))
            throw new ArgumentException("Property code is required.", nameof(propertyCode));

        var cadenceLabel = isMonthly ? "Monthly" : "Annual";
        return $"{propertyCode.Trim()}: Owner: {cadenceLabel} Linen & Towel";
    }

    // Example: BAR505: Owner: Annual Linen & Towel Unused Portion
    public static string BuildOwnerLinenAndTowelUnusedMemo(string propertyCode)
    {
        if (string.IsNullOrWhiteSpace(propertyCode))
            throw new ArgumentException("Property code is required.", nameof(propertyCode));

        return $"{propertyCode.Trim()}: Owner: Annual Linen & Towel Unused Portion";
    }

    #endregion

    #region Linen And Towel Memo

    // Example: BAR505: Monthly Linen & Towel
    public static string BuildLinenAndTowelJournalMemo(string propertyCode, bool isMonthly)
    {
        if (string.IsNullOrWhiteSpace(propertyCode))
            throw new ArgumentException("Property code is required.", nameof(propertyCode));

        var cadenceLabel = isMonthly ? "Monthly" : "Annual";
        return $"{propertyCode.Trim()}: {cadenceLabel} Linen & Towel";
    }

    // Example: BAR505: Monthly Linen & Towel
    public static string BuildLinenAndTowelIncomeMemo(string propertyCode, bool isMonthly)
    {
        if (string.IsNullOrWhiteSpace(propertyCode))
            throw new ArgumentException("Property code is required.", nameof(propertyCode));

        var cadenceLabel = isMonthly ? "Monthly" : "Annual";
        return $"{propertyCode.Trim()}: {cadenceLabel} Linen & Towel";
    }

    // Example: BAR505: Annual Linen & Towel Unused Portion
    public static string BuildLinenAndTowelUnusedMemo(string propertyCode)
    {
        if (string.IsNullOrWhiteSpace(propertyCode))
            throw new ArgumentException("Property code is required.", nameof(propertyCode));

        return $"{propertyCode.Trim()}: Annual Linen & Towel Unused Portion";
    }

    #endregion

    #region Transfer And Deposit Memo

    // Example: TR-123: Transfer: 3/11/2026
    public static string BuildTransferMemo(string transferCode, DateOnly transferDate)
    {
        if (string.IsNullOrWhiteSpace(transferCode))
            throw new ArgumentException("Transfer code is required.", nameof(transferCode));
        if (transferDate == default)
            throw new ArgumentException("Transfer date is required.", nameof(transferDate));

        return $"{transferCode.Trim()}: Transfer: {transferDate:M'/'d'/'yyyy}";
    }

    // Example: TR-123: Transfer: 3/11/2026
    public static JournalEntryMemoMatch MatchTransferMemo(string? journalMemo, string? lineMemo = null)
        => MatchTransferMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchTransferMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedMemo) || !normalizedMemo.Contains(": Transfer: ", StringComparison.Ordinal))
            return JournalEntryMemoMatch.None;

        var parts = normalizedMemo.Split(": Transfer: ", 2, StringSplitOptions.None);
        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.Transfer,
            SourceCode = parts[0].Trim(),
            Detail = parts.Length > 1 ? parts[1].Trim() : string.Empty
        };
    }

    // Example: DP-123: Deposit: Wells Fargo 3/11/2026
    public static string BuildDepositMemo(string depositCode, string bankAccountDisplayName, DateOnly depositDate)
    {
        if (string.IsNullOrWhiteSpace(depositCode))
            throw new ArgumentException("Deposit code is required.", nameof(depositCode));
        if (string.IsNullOrWhiteSpace(bankAccountDisplayName))
            throw new ArgumentException("Bank account display name is required.", nameof(bankAccountDisplayName));
        if (depositDate == default)
            throw new ArgumentException("Deposit date is required.", nameof(depositDate));

        return $"{depositCode.Trim()}: Deposit: {bankAccountDisplayName.Trim()} {depositDate:M'/'d'/'yyyy}";
    }

    // Example: DP-123: Deposit: Wells Fargo 3/11/2026
    public static JournalEntryMemoMatch MatchDepositMemo(string? journalMemo, string? lineMemo = null)
        => MatchDepositMemo(CoalesceJournalEntryMemo(journalMemo, lineMemo));

    public static JournalEntryMemoMatch MatchDepositMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedMemo) || !normalizedMemo.Contains(": Deposit: ", StringComparison.Ordinal))
            return JournalEntryMemoMatch.None;

        var parts = normalizedMemo.Split(": Deposit: ", 2, StringSplitOptions.None);
        return new JournalEntryMemoMatch
        {
            Category = JournalEntryMemoCategory.Deposit,
            SourceCode = parts[0].Trim(),
            Detail = parts.Length > 1 ? parts[1].Trim() : string.Empty
        };
    }

    #endregion

    #region Bill And Receipt Memo

    // Example: RC-000123: Bill: Carpet Clean
    public static string BuildBillMemo(string receiptCode, string description)
    {
        if (string.IsNullOrWhiteSpace(receiptCode))
            throw new ArgumentException("Receipt code is required.", nameof(receiptCode));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.", nameof(description));

        return $"{receiptCode.Trim()}: Bill: {description.Trim()}";
    }

    // Example: RC-000123: Receipt: Spoons
    public static string BuildReceiptMemo(string receiptCode, string description)
    {
        if (string.IsNullOrWhiteSpace(receiptCode))
            throw new ArgumentException("Receipt code is required.", nameof(receiptCode));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.", nameof(description));

        return $"{receiptCode.Trim()}: Receipt: {description.Trim()}";
    }

    // Example: RC-000123: Owner: Spoons
    public static string BuildOwnerReceiptMemo(string receiptCode, string description)
    {
        if (string.IsNullOrWhiteSpace(receiptCode))
            throw new ArgumentException("Receipt code is required.", nameof(receiptCode));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.", nameof(description));

        return $"{receiptCode.Trim()}: Owner: {description.Trim()}";
    }

    // Example: RC-000123: Receipt: Visa
    public static string BuildReceiptBankCardMemo(string receiptCode, string bankCardDisplayName)
    {
        if (string.IsNullOrWhiteSpace(receiptCode))
            throw new ArgumentException("Receipt code is required.", nameof(receiptCode));
        if (string.IsNullOrWhiteSpace(bankCardDisplayName))
            throw new ArgumentException("Bank card display name is required.", nameof(bankCardDisplayName));

        return $"{receiptCode.Trim()}: Receipt: {bankCardDisplayName.Trim()}";
    }

    // Example: RC-000123: Receipt: Denver Office
    public static string BuildReceiptOfficeMemo(string receiptCode, string officeName)
    {
        if (string.IsNullOrWhiteSpace(receiptCode))
            throw new ArgumentException("Receipt code is required.", nameof(receiptCode));
        if (string.IsNullOrWhiteSpace(officeName))
            throw new ArgumentException("Office name is required.", nameof(officeName));

        return $"{receiptCode.Trim()}: Receipt: {officeName.Trim()}";
    }

    #endregion

    #region Retained Earnings Memo

    public static string BuildRetainedEarningsMemo(DateOnly processingDate)
        => $"Retained Earnings for {processingDate:MM'/'dd'/'yyyy}";

    #endregion

    #region Departure And Pet Memo

    // Example: R-001053: Departure Fee
    public static string BuildDepartureFeeMemo(string reservationCode)
    {
        if (string.IsNullOrWhiteSpace(reservationCode))
            throw new ArgumentException("Reservation code is required.", nameof(reservationCode));

        return $"{reservationCode.Trim()}: Departure Fee";
    }

    // Example: R-001053: Departure Fee
    public static string BuildDepartureFeeIncomeMemo(string reservationCode)
    {
        if (string.IsNullOrWhiteSpace(reservationCode))
            throw new ArgumentException("Reservation code is required.", nameof(reservationCode));

        return $"{reservationCode.Trim()}: Departure Fee";
    }

    // Example: R-001053: Departure Fee
    public static string BuildDeparturesMemo(string reservationCode)
    {
        if (string.IsNullOrWhiteSpace(reservationCode))
            throw new ArgumentException("Reservation code is required.", nameof(reservationCode));

        return $"{reservationCode.Trim()}: Departure Fee";
    }

    // Example: R-001053: Pet Fee
    public static string BuildPetFeeMemo(string reservationCode)
    {
        if (string.IsNullOrWhiteSpace(reservationCode))
            throw new ArgumentException("Reservation code is required.", nameof(reservationCode));

        return $"{reservationCode.Trim()}: Pet Fee";
    }

    #endregion

    #region Memo Parsing

    public static string CoalesceJournalEntryMemo(string? journalMemo, string? lineMemo)
    {
        var lineText = (lineMemo ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(lineText))
            return lineText;

        return (journalMemo ?? string.Empty).Trim();
    }

    public static string? TryParseInvoiceSourceCodeFromMemo(string? memo) => TryParseInvoiceSourceCodeFromMemo(memo, out var sourceCode) ? sourceCode : null;

    public static bool TryParseInvoiceSourceCodeFromMemo(string? memo, out string sourceCode)
    {
        sourceCode = string.Empty;
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedMemo))
            return false;

        foreach (Match match in InvoiceSourceCodePattern.Matches(normalizedMemo))
        {
            var candidate = match.Value.Trim();
            if (InvoiceSourceCodePattern.IsMatch(candidate))
            {
                sourceCode = candidate;
                return true;
            }
        }

        return false;
    }

    public static string? TryParseDocumentSourceCodeFromMemo(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedMemo))
            return null;

        foreach (Match match in DocumentSourceCodePattern.Matches(normalizedMemo))
        {
            var candidate = match.Value.Trim();
            if (!string.IsNullOrWhiteSpace(candidate))
                return candidate;
        }

        return ExtractMemoSourceCode(normalizedMemo);
    }

    public static string? TryParseMemoSourceCode(string? memo) => ExtractMemoSourceCode(memo);

    public static string StripTenantPaymentMemoForDisplay(string? memo)
    {
        var trimmed = (memo ?? string.Empty).Trim();
        var paymentIndex = trimmed.IndexOf(": Payment: ", StringComparison.Ordinal);
        if (paymentIndex >= 0)
            return trimmed[(paymentIndex + ": Payment: ".Length)..].Trim();

        var prePaymentIndex = trimmed.IndexOf(": Prepayment: ", StringComparison.Ordinal);
        if (prePaymentIndex >= 0)
            return trimmed[(prePaymentIndex + ": Prepayment: ".Length)..].Trim();

        return trimmed;
    }

    public static string StripOwnerMemoPrefixForDisplay(string? memo)
    {
        var trimmed = (memo ?? string.Empty).Trim();
        var ownerIndex = trimmed.IndexOf(": Owner: ", StringComparison.Ordinal);
        if (ownerIndex < 0)
            return StripTrailingPaymentLabel(trimmed);

        var detail = trimmed[(ownerIndex + ": Owner: ".Length)..].Trim();
        if (detail.StartsWith("Expected: ", StringComparison.Ordinal))
            detail = detail["Expected: ".Length..].Trim();
        else if (detail.StartsWith("Actual: ", StringComparison.Ordinal))
            return StripPaymentDescription(detail["Actual: ".Length..].Trim());
        else if (detail.StartsWith("Payment: ", StringComparison.Ordinal))
            detail = detail["Payment: ".Length..].Trim();

        return StripTrailingPaymentLabel(detail);
    }

    // Owner Actual memos end with the payment's description, which can hold dates of its own: stop at the rent dates. Fee lines keep their percentage.
    private static string StripPaymentDescription(string detail)
    {
        if (OwnerGrossPercentFeeMemoPattern.IsMatch(detail))
            return detail;

        var serviceDates = ServiceDatesPattern.Match(detail);
        return serviceDates.Success ? detail[..(serviceDates.Index + serviceDates.Length)].Trim() : StripTrailingPaymentLabel(detail);
    }

    /// <summary>The service dates of a rent memo, with their parentheses, or blank when it has none.</summary>
    public static string GetServiceDatesForDisplay(string? memo) => ServiceDatesPattern.Match(memo ?? string.Empty).Value;

    private static string StripTrailingPaymentLabel(string detail)
    {
        var match = TrailingParenPattern.Match(detail);
        if (!match.Success)
            return detail;

        var suffix = match.Groups[2].Value;
        if (suffix.Contains('%') || suffix.Contains('/'))
            return detail;

        return match.Groups[1].Value.Trim();
    }

    private static string ExtractMemoSourceCode(string? memo)
    {
        var normalizedMemo = (memo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedMemo))
            return string.Empty;

        var separatorIndex = normalizedMemo.IndexOf(':');
        return separatorIndex > 0 ? normalizedMemo[..separatorIndex].Trim() : normalizedMemo;
    }

    #endregion
}
