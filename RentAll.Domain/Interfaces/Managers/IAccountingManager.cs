using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Managers;

public interface IAccountingManager
{
    #region Ledger Lines
    Task<List<LedgerLine>> CreateLedgerLinesForOrganizationIdAsync(Organization organization, DateOnly startDate, DateOnly endDate);
    Task CreateDefaultCostCodeAsync(Guid organizationId, int officeId);
    Task<List<LedgerLine>> CreateLedgerLinesForReservationIdAsync(Reservation reservation, DateOnly invoiceDate, DateOnly startDate, DateOnly endDate);
    List<LedgerLine> GetLedgerLinesByReservationIdAsync(Reservation reservation, DateOnly startDate, DateOnly endDate, int rentalCostCodeId);
    Task<IReadOnlyList<Invoice>> GetPreBillingInvoicesAsync(Guid organizationId, string officeIds, DateOnly billingMonth, Guid currentUser);
    Task<List<LedgerLine>> CreateTenantLedgerLinesForReservationAsync(Reservation reservation, TenantIncidentals tenantIncidentals, DateOnly invoiceDate, DateOnly startDate, DateOnly endDate);
    Task<IReadOnlyList<Invoice>> GetMissingInvoicesAsync(Guid organizationId, string officeIds, Guid currentUser, DateOnly? startDate = null, DateOnly? endDate = null);
    Task RebuildReservationBilledMatchupAsync(Guid organizationId, string officeIds, Guid currentUser);
    Task<IReadOnlyList<Billed>> GetBilledMatchupAsync(Guid organizationId, string officeIds);
    Task<IReadOnlyList<Billed>> GetBilledByReservationIdAsync(Guid organizationId, Guid reservationId);
    Task<Billed> CreateBilledAsync(Billed billed, Guid currentUser);
    Task<Billed?> UpdateBilledByReservationIdAsync(Billed billed, Guid currentUser);
    Task DeleteBilledByReservationIdAsync(Guid organizationId, Guid reservationId);
    Task<Billed?> SetBilledIgnoreByIdAsync(Guid organizationId, int billedId, bool ignore, Guid currentUser);
    Task<IReadOnlyList<Invoice>> GetReservationInvoicePreviewsAsync(Guid organizationId, Guid reservationId, Guid currentUser);
    #endregion

    #region Payments
    Task<InvoicePayment> ApplyPaymentToInvoicesAsync(List<Guid> invoiceGuids, Guid organizationId, string offices, int costCodeId, string description, decimal amountPaid, DateOnly paymentDate, Guid currentUser);
    Task<Payment> ApplyInvoicePaymentAsync(Payment payment, IReadOnlyList<Guid>? autoSplitInvoiceIds, IReadOnlyList<PaymentInvoiceAllocation>? explicitAllocations, string officeAccess, Guid currentUser);
    /// <summary>Splits a card charge across the reservation's unpaid invoices with the card type's surcharge (reads only).</summary>
    Task<CardSurchargePlan> PlanCardSurchargeAsync(Reservation reservation, decimal amount, CardType cardType, bool disableSurcharge = false, Guid? payerContactId = null, IReadOnlyCollection<Guid>? onlyInvoiceIds = null);
    /// <summary>After approval: replaces each invoice's creation-time surcharge with this charge's surcharge.</summary>
    Task ApplyCardSurchargePlanAsync(Reservation reservation, CardSurchargePlan plan, string cardLabel, Guid currentUser);
    Task<List<JournalEntry>> ApplyPaymentToOwnersAsync(OwnerPayments ownerPayments, Guid organizationId, string offices, Guid currentUser);
    Task<List<JournalEntry>> CreateJournalEntriesFromOwnerPaymentAsync(OwnerPaymentBatch ownerPaymentBatch, Guid currentUser);
    Task<Reservation> ApplySecurityDepositReturnAsync(Guid reservationId, Guid organizationId, string officeAccess, int chartOfAccountId, string description, decimal amount, DateOnly paymentDate, PaymentType paymentType, Guid currentUser);
    Task<Reservation> UndoSecurityDepositAsync(Guid reservationId, Guid organizationId, string officeAccess, Guid currentUser);
    Task<SecurityDepositUndoPreview> GetSecurityDepositUndoPreviewAsync(Guid reservationId, Guid organizationId);
    Task SetSecurityDepositPaymentProcessedAsync(Guid reservationId, Guid organizationId, bool paymentProcessed, Guid currentUser);
    Task<UnreturnedSecurityDepositsResult> GetUnreturnedSecurityDepositsAsync(Guid organizationId, string officeAccess, int? officeId = null, bool includeCompleted = false);
    Task<int> CountSecurityDepositsNeedingAttentionAsync(Guid organizationId, string officeAccess);
    Task<CheckNumberAssignmentResult> AssignCheckNumbersAsync(Guid organizationId, int officeId, int? bankAccountId, int startingCheckNumber, IEnumerable<Guid> journalEntryIds, Guid currentUser);
    Task<SecurityDepositDetailResult> GetSecurityDepositDetailAsync(Guid reservationId, Guid organizationId, string officeAccess);
    #endregion

    #region Journal Entries
    Task<JournalEntry?> CreateJournalEntryAsync(JournalEntry journalEntry);
    Task<JournalEntry> UpdateJournalEntryAsync(JournalEntry journalEntry);
    Task<JournalEntry> PostJournalEntryAsync(Guid journalEntryId, Guid organizationId, Guid currentUser, DateOnly? accountingPeriod = null);
    Task<JournalEntry> UnpostJournalEntryAsync(Guid journalEntryId, Guid organizationId, Guid currentUser);
    Task<JournalEntry> SoftCloseJournalEntryAsync(Guid journalEntryId, Guid organizationId, Guid currentUser);
    Task<JournalEntry> HardCloseJournalEntryAsync(Guid journalEntryId, Guid organizationId, Guid currentUser);
    Task<CloseAccountingPeriodResult> CloseAccountingPeriodAsync(Guid organizationId, int officeId, DateOnly startDate, DateOnly endDate, PostingStatus closeStatus, IEnumerable<Guid> journalEntryIds, Guid currentUser);
    Task<CloseAccountingPeriodResult> CloseJournalEntriesThroughClosedPeriodAsync(Guid organizationId, int officeId, int closedMonth, int closedYear, int startMonth, int startYear, PostingStatus closeStatus, Guid currentUser);
    Task<CloseAccountingPeriodResult> ResyncAccountingOfficePostingStatusAsync(Guid organizationId, int officeId, int softClosedMonth, int softClosedYear, int hardClosedMonth, int hardClosedYear, int startMonth, int startYear, Guid currentUser);
    Task<CloseAccountingPeriodResult> ReopenHardClosedPostingStatusAfterClosedEndDateAsync(Guid organizationId, int officeId, int hardClosedMonth, int hardClosedYear, Guid currentUser);
    Task<CloseOwnerStatementMonthResult> CloseOwnerStatementMonthAsync(Guid organizationId, DateOnly endDate, IReadOnlyList<OwnerStatementMonthCloseLine> lines, Guid currentUser);
    Task<CloseAccountingPeriodResult> SoftCloseOwnerApJournalEntriesForOwnerStatementMonthAsync(Guid organizationId, DateOnly? startDate, DateOnly endDate, IReadOnlyList<OwnerStatementMonthCloseLine> lines, Guid currentUser);
    Task DeleteJournalEntryAsync(Guid journalEntryId, Guid organizationId);
    Task<JournalEntry?> CreateJournalEntryFromReceiptAsync(Receipt receipt, Guid currentUser);
    Task<JournalEntry?> CreateJournalEntryFromBillAsync(Receipt bill, Guid currentUser);
    Task<JournalEntry?> CreateJournalEntryFromInvoiceAsync(Invoice invoice, Guid currentUser);
    Task<JournalEntry?> CreateJournalEntryFromPaymentAsync(Invoice invoice, LedgerLine paymentLedgerLine, Guid currentUser);
    Task<JournalEntry?> CreateJournalEntriesFromPrePaymentAsync(Invoice invoice, LedgerLine paymentLedgerLine, List<ChartOfAccount> chartOfAccounts, AccountingOffice? accountingOffice, Guid currentUser);
    Task<JournalEntry?> CreatePrePaymentReceivedJournalEntryAsync(Invoice invoice, LedgerLine paymentLedgerLine, List<ChartOfAccount> chartOfAccounts, AccountingOffice? accountingOffice, Guid currentUser);
    Task<JournalEntry?> CreatePrePaymentApplyJournalEntryAsync(Invoice invoice, LedgerLine paymentLedgerLine, List<ChartOfAccount> chartOfAccounts, AccountingOffice? accountingOffice, Guid currentUser);
    Task<List<JournalEntry>> CreateJournalEntriesFromInvoicePaymentDocumentAsync(Guid paymentId, Guid organizationId, Guid currentUser, bool allowPartialAllocationsOnMismatch = false);
    Task<List<JournalEntry>> CreateJournalEntriesFromBillPaymentDocumentAsync(Guid paymentId, Guid organizationId, Guid currentUser);
    Task<List<JournalEntry>> CreateJournalEntriesFromOwnerPaymentDocumentAsync(Guid paymentId, Guid organizationId, Guid currentUser);
    Task<List<JournalEntry>> CreateJournalEntriesFromInvoicePaymentAsync(InvoicePayment invoicePayment, Guid currentUser);
    Task<JournalEntry?> CreateJournalEntryFromDepositAsync(Deposit deposit, Guid currentUser);
    Task<JournalEntry?> CreateJournalEntryFromTransferAsync(Transfer transfer, Guid currentUser);
    Task<JournalEntry?> CreateJournalEntryFromWorkOrderAsync(WorkOrder workOrder, Guid currentUser);
    #endregion

    #region Document Lifecycle

    #region Invoice
    Task<Invoice> CreateInvoiceAsync(Invoice invoice, Guid currentUser);
    Task<Invoice> UpdateInvoiceAsync(Invoice invoice);
    Task<bool> DeleteInvoiceAsync(Guid invoiceId, Guid organizationId, Guid currentUser);
    Task DeleteInvoicesByReservationIdAsync(Guid organizationId, Guid reservationId, Guid currentUser);
    Task ValidateReservationDeactivationAllowedAsync(Guid organizationId, Guid reservationId);
    #endregion

    #region Receipt
    Task<Receipt> CreateReceiptAsync(Receipt receipt, Guid currentUser);
    Task<Receipt> UpdateBillAsync(Receipt bill, Guid currentUser);
    Task RerateForeignBillsForPaymentAsync(IReadOnlyList<PaymentBillAllocation> allocations, Payment? existingPayment, DateOnly paymentDate, Guid organizationId, Guid currentUser);
    Task<string?> ConvertInvoiceToUsdAsync(Invoice invoice, bool amountsInUsd = false);
    Task<string?> RecalculateConvertedInvoiceAsync(Invoice invoice, Invoice existingInvoice, bool refreshExchangeRate, bool amountsInUsd = false);
    Task<string?> ConvertReceiptToUsdAsync(Receipt receipt, ReceiptRateEntry entry);
    Task<string?> RecalculateReceiptCurrencyAsync(Receipt receipt, Receipt existing, bool refreshExchangeRate, int? requestedCurrencyId, ReceiptRateEntry entry);
    Task<Receipt> UpdateReceiptAsync(Receipt receipt, Guid currentUser);
    Task DeleteReceiptAsync(Guid receiptId, Guid organizationId, Guid currentUser);
    #endregion

    #region Work Order
    Task<WorkOrder> CreateWorkOrderAsync(WorkOrder workOrder, Guid currentUser);
    Task<WorkOrder> UpdateWorkOrderAsync(WorkOrder workOrder, Guid currentUser);
    Task DeleteWorkOrderAsync(Guid workOrderId, Guid organizationId, Guid currentUser);
    #endregion

    #region Payment
    Task<Payment> CreatePaymentWithInvoiceAllocationsAsync(Payment payment, IReadOnlyList<PaymentInvoiceAllocation> allocations, string officeAccess, Guid currentUser);
    Task<Payment> CreatePaymentWithBillAllocationsAsync(Payment payment, IReadOnlyList<PaymentBillAllocation> allocations, Guid currentUser);
    Task<Payment> CreatePaymentWithOwnerAllocationsAsync(Payment payment, IReadOnlyList<PaymentOwnerAllocation> allocations, Guid currentUser);
    Task<Payment> UpdatePaymentWithOwnerAllocationsAsync(Payment payment, IReadOnlyList<PaymentOwnerAllocation> allocations, Guid currentUser);
    Task<Payment> UpdatePaymentWithBillAllocationsAsync(Payment payment, IReadOnlyList<PaymentBillAllocation> allocations, Guid currentUser);
    Task<Payment> UpdatePaymentInvoiceAsync(Payment payment, Guid currentUser);
    Task<Payment> UpdatePaymentBillAsync(Payment payment, Guid currentUser);
    Task<Payment> UpdatePaymentWithInvoiceAllocationsAsync(Payment payment, IReadOnlyList<PaymentInvoiceAllocation> allocations, string officeAccess, Guid currentUser);
    Task DeletePaymentAsync(Guid paymentId, Guid organizationId, Guid currentUser);
    #endregion

    #region Deposit
    Task<Deposit> CreateDepositAsync(Deposit deposit, Guid currentUser);
    Task<Deposit> UpdateDepositAsync(Deposit deposit, Guid currentUser);
    Task DeleteDepositAsync(Guid depositId, Guid organizationId, Guid currentUser);
    #endregion

    #region Transfer
    Task<Transfer> CreateTransferAsync(Transfer transfer, Guid currentUser);
    Task<Transfer> UpdateTransferAsync(Transfer transfer, Guid currentUser);
    Task<Transfer> PostTransferReportAsync(Guid transferId, Guid organizationId, Guid currentUser);
    Task DeleteTransferAsync(Guid transferId, Guid organizationId, Guid currentUser);
    Task EnrichTransferSplitsForDisplayAsync(Transfer transfer);
    Task<IReadOnlyList<TransferDepositAllocationResult>> ResolveTransferDepositAllocationsAsync(Guid organizationId, int officeId, IReadOnlyList<TransferDepositAllocationRequestItem> items);
    Task<IReadOnlyList<TransferReportLineAllocationResult>> ResolveTransferReportLineAllocationsAsync(Guid organizationId, Guid transferId);
    #endregion

    Task ApplyReconcileClearPostingAsync(IReadOnlyList<ReconcileJournalEntryLineMark> lines, Guid organizationId, Guid currentUser);
    Task ApplyReconcileCompleteSoftCloseAsync(IReadOnlyList<ReconcileJournalEntryLineMark> lines, Guid organizationId, Guid currentUser);
    Task<Reconcile?> RemoveLastReconcileAsync(Guid organizationId, int officeId, int accountId);
    Task<Reconcile?> GetLatestReconciliationAsync(Guid organizationId, int officeId, int accountId);
    #endregion

    #region Default Chart Of Accounts
    int GetDefaultOwnerAccountsPayable(List<ChartOfAccount> chartOfAccounts, int officeId, AccountingOffice? accountingOffice);
    int GetDefaultEscrowOwnersAccount(List<ChartOfAccount> chartOfAccounts, int officeId, AccountingOffice? accountingOffice);
    int GetDefaultRetainedEarningsAccount(List<ChartOfAccount> chartOfAccounts, int officeId, AccountingOffice? accountingOffice);
    int GetDefaultParentRentalIncomeAccount(List<ChartOfAccount> chartOfAccounts, int officeId, Office? office, IReadOnlyDictionary<int, CostCode> costCodeById, AccountingOffice? accountingOffice);
    Task<string> GetRentalIncomeParentAccountIdsAsync(Guid organizationId, string officeIds);
    Task<(string AccountIds, string AccountNos)> GetRentalIncomeParentAccountsAsync(Guid organizationId, string officeIds);
    #endregion

    #region Owner AP Aging
    Task<IReadOnlyList<JournalEntryLineSearchResult>> SearchOwnerApAgingJournalEntryLinesAsync(Guid organizationId, IReadOnlyList<int> officeIds, DateOnly? endDate, bool includeUnposted = true);
    Task<IReadOnlyList<JournalEntryLineSearchResult>> FilterOwnerApAgingJournalEntryLinesAsync(Guid organizationId, IReadOnlyList<JournalEntryLineSearchResult> lines);
    #endregion

    #region Journal Entry Sync
    Task<JournalEntrySyncResult> SyncInvoiceJournalEntriesAsync(Guid organizationId, string officeIds, Guid currentUser, IProgress<JournalEntrySyncProgress>? progress = null);
    Task<JournalEntrySyncResult> SyncPaymentJournalEntriesAsync(Guid organizationId, string officeIds, Guid currentUser, IProgress<JournalEntrySyncProgress>? progress = null, bool syncDocumentLinksAtEnd = true);
    Task<JournalEntrySyncResult> ClearInvoiceJournalEntriesAsync(Guid organizationId, string officeIds);
    Task<JournalEntrySyncResult> SyncBillJournalEntriesAsync(Guid organizationId, string officeIds, Guid currentUser, IProgress<JournalEntrySyncProgress>? progress = null);
    Task<JournalEntrySyncResult> ClearBillJournalEntriesAsync(Guid organizationId, string officeIds);
    Task<JournalEntrySyncResult> SyncReceiptJournalEntriesAsync(Guid organizationId, string officeIds, Guid currentUser, IProgress<JournalEntrySyncProgress>? progress = null);
    Task<JournalEntrySyncResult> ClearReceiptJournalEntriesAsync(Guid organizationId, string officeIds);
    Task<JournalEntrySyncResult> SyncWorkOrderJournalEntriesAsync(Guid organizationId, string officeIds, Guid currentUser, IProgress<JournalEntrySyncProgress>? progress = null);
    Task<JournalEntrySyncResult> SyncDepositJournalEntriesAsync(Guid organizationId, string officeIds, Guid currentUser, IProgress<JournalEntrySyncProgress>? progress = null, bool syncDocumentLinksAtEnd = true);
    Task<JournalEntrySyncResult> SyncTransferJournalEntriesAsync(Guid organizationId, string officeIds, Guid currentUser, IProgress<JournalEntrySyncProgress>? progress = null, bool syncDocumentLinksAtEnd = true);
    Task SyncDocumentLinksAsync(Guid organizationId, string officeIds, Guid currentUser, IProgress<JournalEntrySyncProgress>? progress = null);
    Task<JournalEntrySyncResult> RepairDocumentLinksForHealthFixAsync(Guid organizationId, string officeIds, Guid currentUser, IProgress<JournalEntrySyncProgress>? progress = null);
    Task<JournalEntrySyncResult> RepairDepositAndTransferSplitLinksAsync(Guid organizationId, string officeIds, Guid currentUser, IProgress<JournalEntrySyncProgress>? progress = null);
    Task<JournalEntrySyncResult> SyncPeriodicFeeJournalEntriesAsync(
        Guid organizationId,
        string officeIds,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        IProgress<JournalEntrySyncProgress>? progress = null);
    Task<JournalEntrySyncResult> ClearAllJournalEntriesAsync(Guid organizationId, string officeIds);
    Task<JournalEntrySyncResult> SyncJournalEntriesForHealthFixAsync(
        Guid organizationId,
        string officeIds,
        string syncType,
        IReadOnlyList<Guid> documentIds,
        int? paymentKindId,
        Guid currentUser,
        IProgress<JournalEntrySyncProgress>? progress = null);
    Task StampHealthIssuePostedJournalEntriesAsync(Guid organizationId, string officeIds, DocumentHealthResult result);
    Task OmitSecurityDepositTransferLineAmountMismatchesAsync(DocumentHealthResult result);
    Task<JournalEntrySyncResult> RebuildHealthDocumentJournalEntriesAsync(Guid organizationId, int officeId, string documentType, Guid documentId, Guid? relatedId, Guid currentUser);
    #endregion

    #region Periodic Tasks
    Task<int> ProcessDepartureFeesAsync(Guid organizationId, string officeIds, DateOnly? startDate = null, DateOnly? endDate = null, CancellationToken cancellationToken = default, bool logDecisions = false);
    Task CreateJournalEntriesForDepartedReservationsAsync(Guid organizationId, IReadOnlyCollection<ReservationDeparture> reservations, CancellationToken cancellationToken, bool logDecisions = false);
    Task CreateJournalEntriesForLinensAndTowelsAsync(Guid organizationId, IReadOnlyCollection<PropertyAgreement> monthlyAgreements, IReadOnlyCollection<PropertyAgreement> annualAgreements, CancellationToken cancellationToken, DateOnly? processingDate = null);
    Task<int> ProcessRetainedEarningsAsync(Guid organizationId, string officeIds, DateOnly? startDate = null, DateOnly? endDate = null, CancellationToken cancellationToken = default, bool logDecisions = false);
    Task CreateJournalEntriesForRetainedEarningsAsync(Guid organizationId, IReadOnlyCollection<AccountingOffice> accountingOffices, DateOnly processingDate, CancellationToken cancellationToken, bool logDecisions = false);
    Task<JournalEntry> PreviewRetainedEarningsJournalEntryForFiscalYearEndAsync(Guid organizationId, int officeId, int fiscalYearEndYear, CancellationToken cancellationToken = default);
    #endregion
}
