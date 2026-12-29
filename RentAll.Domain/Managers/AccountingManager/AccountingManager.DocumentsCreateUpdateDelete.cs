using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

public partial class AccountingManager
{
    #region Invoice

    public async Task<Invoice> CreateInvoiceAsync(Invoice invoice, Guid currentUser)
    {
        await ApplyInvoiceRecipientNameAsync(invoice);
        await EnsureCompanyMarkupLedgerLineOnInvoiceAsync(invoice);
        await StripReferralLinesUnlessNetInvoiceAsync(invoice);
        var created = await _accountingRepository.CreateAsync(invoice);
        var createdPaymentIds = await CreateAndLinkPaymentDocumentsForUnlinkedInvoiceLinesAsync(created, currentUser);
        try
        {
            await CreateJournalEntryFromInvoiceAsync(created, currentUser);
            foreach (var paymentId in createdPaymentIds)
                await CreateJournalEntriesFromInvoicePaymentDocumentAsync(paymentId, created.OrganizationId, currentUser);
            await EnsureInvoicePostingStatusComplianceAsync(created, currentUser);
            var invoiceForReferralSync = await GetInvoiceForReferralDocumentSyncAsync(created);
            try
            {
                await SyncReferralSeparateInvoiceForMainInvoiceAsync(invoiceForReferralSync, currentUser);
            }
            catch (Exception ex)
            {
                LogApplicationDiagnostic(
                    "SyncReferralSeparateInvoiceFailed",
                    $"InvoiceCode={invoiceForReferralSync.InvoiceCode}",
                    ex,
                    invoiceForReferralSync.OrganizationId,
                    invoiceForReferralSync.OfficeId);
            }

            var referralSync = await SyncReferralBillForMainInvoiceAsync(invoiceForReferralSync, currentUser);
            created.ReferralBillCreated = referralSync.BillCreated;
            created.ReferralVendorCreated = referralSync.VendorCreated;
            return created;
        }
        catch
        {
            foreach (var paymentId in createdPaymentIds)
                await TryDeleteIncompletePaymentAsync(paymentId, created.OrganizationId, currentUser);
            throw;
        }
    }

    public async Task<Invoice> UpdateInvoiceAsync(Invoice invoice)
    {
        var existingInvoice = await _accountingRepository.GetInvoiceByIdAsync(invoice.InvoiceId, invoice.OrganizationId);
        if (existingInvoice == null)
            throw new Exception("Invoice not found");

        var snapshot = existingInvoice;

        var postingStatusId = await ApplySourceDocumentEditReconcileInvalidationAsync(existingInvoice.PostingStatusId, existingInvoice.OrganizationId, existingInvoice.OfficeId, invoice.InvoiceDate, invoice.AccountingPeriod, invoice.ModifiedBy, () => LoadJournalEntriesForInvoiceDocumentAsync(existingInvoice.OrganizationId, existingInvoice));

        MergeInvoiceHeaderFromExisting(invoice, existingInvoice);
        await ApplyInvoiceRecipientNameAsync(invoice);
        invoice.PostingStatusId = postingStatusId;
        await EnsureCompanyMarkupLedgerLineOnInvoiceAsync(invoice);
        await StripReferralLinesUnlessNetInvoiceAsync(invoice);
        await ValidateInvoiceUpdatePreservesDepositedPaymentsAsync(invoice, existingInvoice);

        var updatedInvoice = await _accountingRepository.UpdateByIdAsync(invoice);
        var createdPaymentIds = new List<Guid>();

        try
        {
            createdPaymentIds = await CreateAndLinkPaymentDocumentsForUnlinkedInvoiceLinesAsync(updatedInvoice, invoice.ModifiedBy);
            await SyncLinkedPaymentsFromInvoiceAsync(updatedInvoice, existingInvoice, invoice.ModifiedBy);
            await TryReplaceJournalEntriesFromInvoiceAsync(updatedInvoice, existingInvoice);
            await EnsureInvoicePostingStatusComplianceAsync(updatedInvoice, invoice.ModifiedBy);
            var invoiceForReferralSync = await GetInvoiceForReferralDocumentSyncAsync(updatedInvoice);
            try
            {
                await SyncReferralSeparateInvoiceForMainInvoiceAsync(invoiceForReferralSync, invoice.ModifiedBy);
            }
            catch (Exception ex)
            {
                LogApplicationDiagnostic(
                    "SyncReferralSeparateInvoiceFailed",
                    $"InvoiceCode={invoiceForReferralSync.InvoiceCode}",
                    ex,
                    invoiceForReferralSync.OrganizationId,
                    invoiceForReferralSync.OfficeId);
            }

            await SyncReferralBillForMainInvoiceAsync(invoiceForReferralSync, invoice.ModifiedBy);
            return updatedInvoice;
        }
        catch
        {
            foreach (var paymentId in createdPaymentIds)
                await TryDeleteIncompletePaymentAsync(paymentId, updatedInvoice.OrganizationId, invoice.ModifiedBy);
            await RestoreInvoiceSnapshotAsync(snapshot);
            throw;
        }
    }

    private static void MergeInvoiceHeaderFromExisting(Invoice incoming, Invoice existing)
    {
        incoming.OrganizationId = existing.OrganizationId;
        incoming.InvoiceCode = existing.InvoiceCode;
        incoming.ReservationId = existing.ReservationId;
        incoming.CurrencyId = existing.CurrencyId;
        incoming.ExchangeRate ??= existing.ExchangeRate;
        incoming.ExchangeRateDate ??= existing.ExchangeRateDate;
        incoming.ExchangeRateRetrievedOn ??= existing.ExchangeRateRetrievedOn;
        incoming.PostingStatusId = existing.PostingStatusId;
        incoming.CreatedBy = existing.CreatedBy;
        incoming.CreatedOn = existing.CreatedOn;
    }

    public async Task<bool> DeleteInvoiceAsync(Guid invoiceId, Guid organizationId, Guid currentUser)
    {
        if (invoiceId == Guid.Empty)
            throw new ArgumentException("InvoiceId is required.", nameof(invoiceId));

        var invoice = await _accountingRepository.GetInvoiceByIdAsync(invoiceId, organizationId);
        if (invoice == null)
            throw new Exception("Invoice not found");

        if (invoice.PaidAmount != 0)
            throw new InvalidOperationException("Invoices with payments applied cannot be deleted.");

        var deletedReferralBills = await TryDeleteReferralBillForMainAsync(invoice, null, currentUser);
        await DeleteJournalEntriesForInvoiceAsync(invoice);
        await _accountingRepository.DeleteInvoiceByIdAsync(invoiceId, organizationId);
        return deletedReferralBills > 0;
    }

    public async Task DeleteInvoicesByReservationIdAsync(Guid organizationId, Guid reservationId, Guid currentUser)
    {
        if (reservationId == Guid.Empty)
            throw new ArgumentException("ReservationId is required.", nameof(reservationId));

        var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, organizationId)
            ?? throw new Exception("Reservation not found");

        if (reservation.OfficeId <= 0)
            throw new Exception("Reservation office is required");

        var invoices = (await _accountingRepository.GetInvoicesAsync(new InvoiceGetCriteria
        {
            OrganizationId = organizationId,
            OfficeIds = reservation.OfficeId.ToString(),
            ReservationId = reservationId,
            IncludeInactive = true,
            IncludePaid = true
        })).ToList();

        if (invoices.Any(invoice => invoice.PaidAmount != 0))
            throw new InvalidOperationException("This reservation has paid invoices and cannot be deleted.");

        foreach (var invoice in invoices)
            await DeleteInvoiceAsync(invoice.InvoiceId, organizationId, currentUser);
    }

    private Task RestoreInvoiceSnapshotAsync(Invoice snapshot)
        => _accountingRepository.UpdateByIdAsync(snapshot);

    #endregion

    #region Receipt

    public async Task<Receipt> CreateReceiptAsync(Receipt receipt, Guid currentUser)
    {
        var created = await _maintenanceRepository.CreateReceiptAsync(receipt);

        if (created.BankCardId == null)
            await CreateJournalEntryFromBillAsync(created, currentUser);
        else
            await CreateJournalEntryFromReceiptAsync(created, currentUser);

        await EnsureReceiptPostingStatusComplianceAsync(created, currentUser);
        return created;
    }

    public async Task<Receipt> UpdateBillAsync(Receipt bill, Guid currentUser)
    {
        var snapshot = bill.ReceiptId != Guid.Empty
            ? await LoadReceiptSnapshotForRevertAsync(bill.ReceiptId, bill.OrganizationId)
            : null;

        var existingBill = bill.ReceiptId != Guid.Empty
            ? await _maintenanceRepository.GetReceiptByIdAsync(bill.ReceiptId, bill.OrganizationId)
            : null;

        if (existingBill != null)
        {
            bill.PostingStatusId = await ApplySourceDocumentEditReconcileInvalidationAsync(existingBill.PostingStatusId, existingBill.OrganizationId, existingBill.OfficeId, bill.ReceiptDate, bill.AccountingPeriod, currentUser, () => LoadJournalEntriesForReceiptDocumentAsync(existingBill.OrganizationId, existingBill));
        }

        await _maintenanceRepository.UpdateReceiptAsync(bill);
        var freshBill = await _maintenanceRepository.GetReceiptByIdAsync(bill.ReceiptId, bill.OrganizationId)
            ?? throw new Exception("Bill not found after update");

        try
        {
            if (existingBill?.BankCardId is > 0)
                await DeleteJournalEntriesForReceiptAsync(existingBill);

            await EnsureBillPaymentDocumentForPaidBillAsync(freshBill, currentUser);
            await ReplaceJournalEntriesFromBillAsync(freshBill, currentUser);
            await EnsureReceiptPostingStatusComplianceAsync(freshBill, currentUser);
            return freshBill;
        }
        catch
        {
            if (snapshot != null)
                await RestoreReceiptSnapshotAsync(snapshot);

            throw;
        }
    }

    private async Task EnsureBillPaymentDocumentForPaidBillAsync(Receipt bill, Guid currentUser)
    {
        if (bill.ReceiptId == Guid.Empty || bill.PaidAmount <= 0)
            return;

        if (bill.BankCardId is > 0)
            return;

        if (!await IsAccountingFeatureEnabledAsync(bill.OrganizationId))
            return;

        var existingAllocations = await _accountingRepository.GetBillAllocationsByReceiptIdAsync(bill.ReceiptId, bill.OrganizationId);
        if (existingAllocations.Count > 0)
            return;

        try
        {
            bill = await LoadReceiptWithSplitsAsync(bill);

            var chartOfAccountId = await ResolveLegacyBillPaymentBankAccountIdAsync(bill);
            if (chartOfAccountId <= 0)
            {
                await LogAccountingErrorAsync(
                    trigger: "BillPaymentBackfill",
                    organizationId: bill.OrganizationId,
                    officeId: bill.OfficeId,
                    sourceTypeId: (int)SourceType.BillPayment,
                    sourceId: bill.ReceiptId,
                    documentCode: bill.ReceiptCode,
                    accountingPeriod: bill.AccountingPeriod == default ? null : bill.AccountingPeriod,
                    amount: bill.PaidAmount,
                    message: $"Unable to backfill bill payment document for {bill.ReceiptCode}: bank account could not be resolved.",
                    currentUser: currentUser);
                return;
            }

            var allocationDescription = ResolveBillPaymentAllocationDescription(bill, bill.PaymentDescription, null);
            var paymentDescription = (bill.PaymentDescription ?? allocationDescription ?? bill.Description ?? string.Empty).Trim();
            var allocation = new PaymentBillAllocation
            {
                ReceiptId = bill.ReceiptId,
                ReceiptCode = bill.ReceiptCode,
                LineNumber = 1,
                Amount = bill.PaidAmount,
                Description = allocationDescription ?? string.Empty
            };

            var payment = new Payment
            {
                OrganizationId = bill.OrganizationId,
                OfficeId = bill.OfficeId,
                PaymentDate = bill.PaidDate ?? bill.ReceiptDate,
                Amount = bill.PaidAmount,
                Description = paymentDescription,
                PaymentKindId = (int)PaymentKind.Bill,
                PaymentTypeId = bill.PaymentTypeId > 0 ? bill.PaymentTypeId : null,
                ChartOfAccountId = chartOfAccountId,
                IsActive = bill.IsActive,
                CreatedBy = currentUser,
                ModifiedBy = currentUser
            };

            var applications = await PrepareBillPaymentApplicationsAsync(payment, [allocation], currentUser);
            payment.CostCodeId = await ResolveBillPaymentHeaderCostCodeIdAsync(payment, applications);

            await EnsurePaymentCodeAsync(payment);
            var createdPayment = await _accountingRepository.CreatePaymentWithBillAllocationsAsync(payment, [allocation], currentUser);
            try
            {
                await DeleteLegacyBillPaymentJournalEntriesForReceiptAsync(bill);
                await CreateJournalEntriesFromBillPaymentDocumentAsync(createdPayment.PaymentId, bill.OrganizationId, currentUser);
                await EnsurePaymentPostingStatusComplianceAsync(createdPayment, currentUser);
            }
            catch
            {
                await TryDeleteIncompleteBillPaymentAsync(createdPayment.PaymentId, bill.OrganizationId, currentUser);
                throw;
            }
        }
        catch (Exception ex)
        {
            await LogAccountingErrorAsync(
                trigger: "BillPaymentBackfill",
                organizationId: bill.OrganizationId,
                officeId: bill.OfficeId,
                sourceTypeId: (int)SourceType.BillPayment,
                sourceId: bill.ReceiptId,
                documentCode: bill.ReceiptCode,
                accountingPeriod: bill.AccountingPeriod == default ? null : bill.AccountingPeriod,
                amount: bill.PaidAmount,
                message: $"Bill payment backfill failed for {bill.ReceiptCode}: {ex.Message}",
                currentUser: currentUser);
            throw;
        }
    }

    private async Task<int> ResolveLegacyBillPaymentBankAccountIdAsync(Receipt bill)
    {
        var (chartOfAccounts, accountingOffice) = await LoadAccountContextAsync(bill.OrganizationId, bill.OfficeId);
        var liabilityAccountId = GetBillReceiptLiabilityAccountId(bill, chartOfAccounts, accountingOffice);

        var legacyPaymentEntries = await GetJournalEntriesForSourceAsync(
            bill.OrganizationId,
            bill.OfficeId,
            SourceType.BillPayment,
            bill.ReceiptId);

        var resolvedBankAccountId = legacyPaymentEntries
            .Select(entry => ResolveBillPaymentOffsetAccountId(entry, liabilityAccountId))
            .FirstOrDefault(accountId => accountId is > 0);

        return resolvedBankAccountId ?? GetDefaultBankAccount(chartOfAccounts, bill.OfficeId, accountingOffice);
    }

    public async Task<Receipt> UpdateReceiptAsync(Receipt receipt, Guid currentUser)
    {
        var snapshot = receipt.ReceiptId != Guid.Empty
            ? await LoadReceiptSnapshotForRevertAsync(receipt.ReceiptId, receipt.OrganizationId)
            : null;

        var existingReceipt = receipt.ReceiptId != Guid.Empty
            ? await _maintenanceRepository.GetReceiptByIdAsync(receipt.ReceiptId, receipt.OrganizationId)
            : null;

        if (existingReceipt != null)
        {
            receipt.PostingStatusId = await ApplySourceDocumentEditReconcileInvalidationAsync(existingReceipt.PostingStatusId, existingReceipt.OrganizationId, existingReceipt.OfficeId, receipt.ReceiptDate, receipt.AccountingPeriod, currentUser, () => LoadJournalEntriesForReceiptDocumentAsync(existingReceipt.OrganizationId, existingReceipt));
        }

        var updatedReceipt = await _maintenanceRepository.UpdateReceiptAsync(receipt);
        var freshReceipt = await _maintenanceRepository.GetReceiptByIdAsync(updatedReceipt.ReceiptId, updatedReceipt.OrganizationId)
            ?? throw new Exception("Receipt not found after update");

        try
        {
            if (existingReceipt != null && existingReceipt.BankCardId is not > 0)
                await DeleteJournalEntriesForBillAsync(existingReceipt);

            await ReplaceJournalEntriesFromReceiptAsync(freshReceipt, currentUser);
            await EnsureReceiptPostingStatusComplianceAsync(freshReceipt, currentUser);
            return freshReceipt;
        }
        catch
        {
            if (snapshot != null)
                await RestoreReceiptSnapshotAsync(snapshot);

            throw;
        }
    }

    public async Task DeleteReceiptAsync(Guid receiptId, Guid organizationId, Guid currentUser)
    {
        if (receiptId == Guid.Empty)
            throw new ArgumentException("ReceiptId is required.", nameof(receiptId));

        var receipt = await _maintenanceRepository.GetReceiptByIdAsync(receiptId, organizationId);
        if (receipt == null)
            throw new Exception("Receipt record not found");

        if (receipt.BankCardId == null)
            await DeleteJournalEntriesForBillAsync(receipt);
        else
            await DeleteJournalEntriesForReceiptAsync(receipt);

        await _maintenanceRepository.DeleteReceiptByIdAsync(receiptId, organizationId, currentUser);
    }

    private async Task<Receipt> LoadReceiptSnapshotForRevertAsync(Guid receiptId, Guid organizationId)
    {
        var receipt = await _maintenanceRepository.GetReceiptByIdAsync(receiptId, organizationId)
            ?? throw new Exception("Receipt not found");
        return await LoadReceiptWithSplitsAsync(receipt);
    }

    private Task RestoreReceiptSnapshotAsync(Receipt snapshot)
        => _maintenanceRepository.UpdateReceiptAsync(snapshot);

    #endregion

    #region Work Order

    public async Task<WorkOrder> CreateWorkOrderAsync(WorkOrder workOrder, Guid currentUser)
    {
        var created = await _maintenanceRepository.CreateWorkOrderAsync(workOrder);
        await CreateJournalEntryFromWorkOrderAsync(created, currentUser);
        await EnsureWorkOrderPostingStatusComplianceAsync(created, currentUser);
        return created;
    }

    public async Task<WorkOrder> UpdateWorkOrderAsync(WorkOrder workOrder, Guid currentUser)
    {
        var snapshot = workOrder.WorkOrderId != Guid.Empty
            ? await LoadWorkOrderSnapshotForRevertAsync(workOrder.WorkOrderId, workOrder.OrganizationId)
            : null;

        var existingWorkOrder = workOrder.WorkOrderId != Guid.Empty
            ? await _maintenanceRepository.GetWorkOrderByIdAsync(workOrder.WorkOrderId, workOrder.OrganizationId)
            : null;

        if (existingWorkOrder != null)
        {
            workOrder.PostingStatusId = await ApplySourceDocumentEditReconcileInvalidationAsync(existingWorkOrder.PostingStatusId, existingWorkOrder.OrganizationId, existingWorkOrder.OfficeId, workOrder.WorkOrderDate, workOrder.AccountingPeriod, currentUser, () => LoadJournalEntriesForWorkOrderDocumentAsync(existingWorkOrder.OrganizationId, existingWorkOrder));
        }

        var updatedWorkOrder = await _maintenanceRepository.UpdateWorkOrderAsync(workOrder);
        var freshWorkOrder = await _maintenanceRepository.GetWorkOrderByIdAsync(updatedWorkOrder.WorkOrderId, updatedWorkOrder.OrganizationId)
            ?? throw new Exception("Work order not found after update");

        try
        {
            await TryReplaceJournalEntriesFromWorkOrderAsync(freshWorkOrder, currentUser);
            await EnsureWorkOrderPostingStatusComplianceAsync(freshWorkOrder, currentUser);
            return freshWorkOrder;
        }
        catch
        {
            if (snapshot != null)
                await RestoreWorkOrderSnapshotAsync(snapshot);

            throw;
        }
    }

    public async Task DeleteWorkOrderAsync(Guid workOrderId, Guid organizationId, Guid currentUser)
    {
        if (workOrderId == Guid.Empty)
            throw new ArgumentException("WorkOrderId is required.", nameof(workOrderId));

        var workOrder = await _maintenanceRepository.GetWorkOrderByIdAsync(workOrderId, organizationId);
        if (workOrder == null)
            throw new Exception("Work order record not found");

        await DeleteJournalEntriesForWorkOrderAsync(workOrder);
        await _maintenanceRepository.DeleteWorkOrderByIdAsync(workOrderId, organizationId, currentUser);
    }

    private async Task<WorkOrder> LoadWorkOrderSnapshotForRevertAsync(Guid workOrderId, Guid organizationId)
    {
        return await _maintenanceRepository.GetWorkOrderByIdAsync(workOrderId, organizationId)
            ?? throw new Exception("Work order not found");
    }

    private Task RestoreWorkOrderSnapshotAsync(WorkOrder snapshot)
        => _maintenanceRepository.UpdateWorkOrderAsync(snapshot);

    #endregion

    #region Payment

    public Task<Payment> CreatePaymentWithInvoiceAllocationsAsync(Payment payment, IReadOnlyList<PaymentInvoiceAllocation> allocations, string officeAccess, Guid currentUser)
        => ApplyInvoicePaymentAsync(payment, null, allocations, officeAccess, currentUser);

    public async Task<Payment> UpdatePaymentInvoiceAsync(Payment payment, Guid currentUser)
    {
        var existing = await _accountingRepository.GetPaymentByIdAsync(payment.PaymentId, payment.OrganizationId)
            ?? throw new Exception("Payment record not found");

        if (existing.PaymentKindId != (int)PaymentKind.Invoice)
            throw new Exception("Bill payments must be updated through bill allocations.");

        payment.PaymentCode = existing.PaymentCode;
        payment.DepositId = existing.DepositId;
        payment.PostingStatusId = await ApplySourceDocumentEditReconcileInvalidationAsync(existing.PostingStatusId, existing.OrganizationId, existing.OfficeId, payment.PaymentDate, default, currentUser, () => LoadJournalEntriesForPaymentDocumentAsync(existing.OrganizationId, existing));

        var updated = await _accountingRepository.UpdatePaymentAsync(payment);
        var freshPayment = await _accountingRepository.GetPaymentByIdAsync(updated.PaymentId, updated.OrganizationId)
            ?? updated;

        try
        {
            await SynchronizeInvoicePaymentLinesFromPaymentAsync(freshPayment, currentUser);
            await CreateJournalEntriesFromInvoicePaymentDocumentAsync(freshPayment.PaymentId, freshPayment.OrganizationId, currentUser);
            await EnsurePaymentPostingStatusComplianceAsync(freshPayment, currentUser);
            await ReconcileDepositSplitsForPaymentAsync(freshPayment, currentUser);
            return freshPayment;
        }
        catch (Exception ex)
        {
            LogApplicationDiagnostic("UpdatePaymentInvoice", ex.Message, ex, payment.OrganizationId, payment.OfficeId);
            existing.ModifiedBy = currentUser;
            await _accountingRepository.UpdatePaymentAsync(existing);
            await SynchronizeInvoicePaymentLinesFromPaymentAsync(existing, currentUser);
            throw;
        }
    }

    public async Task<Payment> UpdatePaymentBillAsync(Payment payment, Guid currentUser)
    {
        var existing = await _accountingRepository.GetPaymentByIdAsync(payment.PaymentId, payment.OrganizationId)
            ?? throw new Exception("Payment record not found");

        if (existing.PaymentKindId != (int)PaymentKind.Bill)
            throw new Exception("Invoice payments must be updated through invoice allocations.");

        payment.PaymentCode = existing.PaymentCode;
        payment.CostCodeId = existing.CostCodeId;
        payment.PostingStatusId = await ApplySourceDocumentEditReconcileInvalidationAsync(existing.PostingStatusId, existing.OrganizationId, existing.OfficeId, payment.PaymentDate, default, currentUser, () => LoadJournalEntriesForPaymentDocumentAsync(existing.OrganizationId, existing));

        var updated = await _accountingRepository.UpdatePaymentAsync(payment);
        var freshPayment = await _accountingRepository.GetPaymentByIdAsync(updated.PaymentId, updated.OrganizationId)
            ?? updated;

        try
        {
            await CreateJournalEntriesFromBillPaymentDocumentAsync(freshPayment.PaymentId, freshPayment.OrganizationId, currentUser);
            await EnsurePaymentPostingStatusComplianceAsync(freshPayment, currentUser);
            return freshPayment;
        }
        catch
        {
            existing.ModifiedBy = currentUser;
            await _accountingRepository.UpdatePaymentAsync(existing);
            throw;
        }
    }

    public Task<Payment> UpdatePaymentWithInvoiceAllocationsAsync(Payment payment, IReadOnlyList<PaymentInvoiceAllocation> allocations, string officeAccess, Guid currentUser)
        => UpdateInvoicePaymentWithExplicitAllocationsAsync(payment, allocations, officeAccess, currentUser);

    public async Task DeletePaymentAsync(Guid paymentId, Guid organizationId, Guid currentUser)
    {
        if (paymentId == Guid.Empty)
            throw new ArgumentException("PaymentId is required.", nameof(paymentId));

        var payment = await _accountingRepository.GetPaymentByIdAsync(paymentId, organizationId);
        if (payment == null)
            throw new Exception("Payment record not found");

        var linkedEntries = await GetJournalEntriesByPaymentIdCachedAsync(payment.OrganizationId, payment.PaymentId);
        var paymentOnDeposit = payment.DepositId is { } depositId && depositId != Guid.Empty;
        var journalOnDeposit = linkedEntries.Any(entry => entry.DepositId is { } journalDepositId && journalDepositId != Guid.Empty);
        if (paymentOnDeposit || journalOnDeposit)
        {
            var paymentLabel = string.IsNullOrWhiteSpace(payment.PaymentCode)
                ? payment.PaymentId.ToString()
                : payment.PaymentCode.Trim();
            throw new InvalidOperationException($"Payment {paymentLabel} is on a deposit and cannot be deleted.");
        }

        await DeleteJournalEntriesForPaymentAsync(payment);

        if (payment.PaymentKindId == (int)PaymentKind.Invoice)
            await ReverseInvoicePaymentApplicationsAsync(payment, currentUser);
        else if (payment.PaymentKindId == (int)PaymentKind.Bill)
            await ReverseBillPaymentApplicationsAsync(payment, currentUser);
        else if (payment.PaymentKindId != (int)PaymentKind.OwnerOutbound
            && payment.PaymentKindId != (int)PaymentKind.OwnerInbound)
            throw new Exception($"Unsupported payment kind: {payment.PaymentKindId}");

        await _accountingRepository.DeletePaymentByIdAsync(paymentId, organizationId, currentUser);
    }

    private async Task ReverseInvoicePaymentApplicationsAsync(Payment payment, Guid currentUser)
    {
        var paymentLedgerLines = await _accountingRepository.GetLedgerLinesByPaymentIdAsync(payment.PaymentId, payment.OrganizationId);
        foreach (var invoiceGroup in paymentLedgerLines.GroupBy(line => line.InvoiceId))
        {
            var invoice = await _accountingRepository.GetInvoiceByIdAsync(invoiceGroup.Key, payment.OrganizationId);
            if (invoice == null)
                continue;

            foreach (var paymentLine in invoiceGroup)
            {
                await DeleteJournalEntriesForInvoicePaymentLedgerLineAsync(invoice, ToInvoicePaymentLedgerLine(paymentLine));
                invoice.PaidAmount -= paymentLine.Amount;
                invoice.LedgerLines.RemoveAll(line => line.LedgerLineId == paymentLine.LedgerLineId);
            }

            invoice.ModifiedBy = currentUser;
            var updatedInvoice = await _accountingRepository.UpdateByIdAsync(invoice, allowPaymentLinkedLineDeletion: true);
            await PruneOrphanedInvoicePaymentJournalEntriesAsync(updatedInvoice, await GetActiveInvoicePaymentLedgerLinesAsync(updatedInvoice));
        }
    }

    #endregion

    #region Deposit

    public async Task<Deposit> CreateDepositAsync(Deposit deposit, Guid currentUser)
    {
        await PrepareDepositForSaveAsync(deposit);

        Deposit? created = null;
        try
        {
            created = await _accountingRepository.CreateDepositAsync(deposit);
            var createdLineIds = (created.Splits ?? []).Select(split => split.JournalEntryLineId).ToList();
            await PrepareDepositForSaveAsync(created);
            if (DepositSplitJournalEntryLineIdsChanged(createdLineIds, created.Splits))
            {
                created.ModifiedBy = currentUser;
                created = await _accountingRepository.UpdateDepositAsync(created);
            }

            await SyncPaymentDepositIdsForDepositAsync(created, currentUser);
            await CreateJournalEntryFromDepositAsync(created, currentUser);
            await EnsureDepositPostingStatusComplianceAsync(created, currentUser);
            return created;
        }
        catch (Exception ex)
        {
            LogApplicationDiagnostic(
                "CreateDeposit",
                ex.Message,
                ex,
                created?.OrganizationId ?? deposit.OrganizationId,
                created?.OfficeId ?? deposit.OfficeId);

            if (created != null)
                await TryDeleteIncompleteDepositAsync(created.DepositId, created.OrganizationId, currentUser);

            throw;
        }
    }

    public async Task<Deposit> UpdateDepositAsync(Deposit deposit, Guid currentUser)
    {
        var existing = await _accountingRepository.GetDepositByIdAsync(deposit.DepositId, deposit.OrganizationId)
            ?? throw new Exception("Deposit not found");

        deposit.CreatedBy = existing.CreatedBy;
        deposit.DepositCode = existing.DepositCode;
        deposit.TransferId = existing.TransferId;
        deposit.TransferCode = existing.TransferCode;
        deposit.PostingStatusId = await ApplySourceDocumentEditReconcileInvalidationAsync(existing.PostingStatusId, existing.OrganizationId, existing.OfficeId, deposit.DepositDate, deposit.AccountingPeriod, currentUser, () => LoadJournalEntriesForDepositDocumentAsync(existing.OrganizationId, existing));

        await PrepareDepositForSaveAsync(deposit);

        try
        {
            await _accountingRepository.UpdateDepositAsync(deposit);

            var freshDeposit = await _accountingRepository.GetDepositByIdAsync(deposit.DepositId, deposit.OrganizationId)
                ?? throw new Exception("Deposit not found after update");

            await SyncPaymentDepositIdsForDepositAsync(freshDeposit, currentUser);
            await TryReplaceJournalEntriesFromDepositAsync(freshDeposit, currentUser);
            await EnsureDepositPostingStatusComplianceAsync(freshDeposit, currentUser);

            return await _accountingRepository.GetDepositByIdAsync(freshDeposit.DepositId, freshDeposit.OrganizationId)
                ?? freshDeposit;
        }
        catch (Exception ex)
        {
            LogApplicationDiagnostic("UpdateDeposit", ex.Message, ex, deposit.OrganizationId, deposit.OfficeId);
            await TryRevertDepositUpdateAsync(existing, currentUser);
            throw;
        }
    }

    public async Task DeleteDepositAsync(Guid depositId, Guid organizationId, Guid currentUser)
    {
        if (depositId == Guid.Empty)
            throw new ArgumentException("DepositId is required.", nameof(depositId));

        var deposit = await _accountingRepository.GetDepositByIdAsync(depositId, organizationId);
        if (deposit == null)
            throw new Exception("Deposit record not found");

        await ClearDepositDocumentLinksAsync(deposit.OrganizationId, deposit.DepositId, currentUser);
        await _accountingRepository.ClearPaymentDepositIdsByDepositIdAsync(
            deposit.OrganizationId,
            deposit.DepositId,
            currentUser);
        await DeleteJournalEntriesForDepositAsync(deposit);
        await _accountingRepository.DeleteDepositByIdAsync(depositId, organizationId, currentUser);
    }

    private async Task TryDeleteIncompleteDepositAsync(Guid depositId, Guid organizationId, Guid currentUser)
    {
        try
        {
            var deposit = await _accountingRepository.GetDepositByIdAsync(depositId, organizationId);
            if (deposit == null)
                return;

            await DeleteDepositAsync(depositId, organizationId, currentUser);
        }
        catch
        {
            // Keep the original create failure.
        }
    }

    private async Task TryRevertDepositUpdateAsync(Deposit existing, Guid currentUser)
    {
        try
        {
            existing.ModifiedBy = currentUser;
            await _accountingRepository.UpdateDepositAsync(existing);
            await SyncPaymentDepositIdsForDepositAsync(existing, currentUser);
            await TryReplaceJournalEntriesFromDepositAsync(existing, currentUser);
        }
        catch
        {
            // Keep the original update failure.
        }
    }

    #endregion

    #region Transfer

    /// <summary>
    /// The transfer pre-save check: prepare the splits, then find any that are not linked. It only reads (nothing is written
    /// until it returns), so each record it reads is read once (PrepareReadOnce).
    /// </summary>
    private async Task<IReadOnlyList<string>> CheckTransferForSaveAsync(Transfer transfer)
    {
        var startedReadOnce = BeginPrepareReadOnce();
        try
        {
            await PrepareTransferForSaveAsync(transfer);
            return await GetUnresolvedTransferSplitMessagesAsync(transfer);
        }
        finally
        {
            if (startedReadOnce)
                EndPrepareReadOnce();
        }
    }

    public async Task<Transfer> CreateTransferAsync(Transfer transfer, Guid currentUser)
    {
        var unresolved = await CheckTransferForSaveAsync(transfer);
        if (unresolved.Count > 0)
        {
            var validationMessage = string.Join(" ", unresolved);
            LogApplicationDiagnostic("CreateTransfer", validationMessage, organizationId: transfer.OrganizationId, officeId: transfer.OfficeId);
            throw new Exception(validationMessage);
        }

        Transfer? created = null;
        try
        {
            created = await _accountingRepository.CreateTransferAsync(transfer);

            // Stamp Deposit.TransferId/TransferCode for every deposit included on this transfer.
            await SyncDepositTransferIdsForTransferAsync(created, currentUser);

            await CreateJournalEntryFromTransferAsync(created, currentUser);
            await EnsureTransferPostingStatusComplianceAsync(created, currentUser);

            return await _accountingRepository.GetTransferByIdAsync(created.TransferId, created.OrganizationId)
                ?? created;
        }
        catch (Exception ex)
        {
            LogApplicationDiagnostic(
                "CreateTransfer",
                ex.Message,
                ex,
                created?.OrganizationId ?? transfer.OrganizationId,
                created?.OfficeId ?? transfer.OfficeId);

            if (created != null)
                await TryDeleteIncompleteTransferAsync(created.TransferId, created.OrganizationId, currentUser);

            throw;
        }
    }

    public async Task<Transfer> UpdateTransferAsync(Transfer transfer, Guid currentUser)
    {
        var existing = await _accountingRepository.GetTransferByIdAsync(transfer.TransferId, transfer.OrganizationId)
            ?? throw new Exception("Transfer not found");

        transfer.CreatedBy = existing.CreatedBy;
        transfer.TransferCode = existing.TransferCode;
        transfer.HasBeenTransfered = existing.HasBeenTransfered;
        transfer.PostingStatusId = await ApplySourceDocumentEditReconcileInvalidationAsync(existing.PostingStatusId, existing.OrganizationId, existing.OfficeId, transfer.TransferDate, transfer.AccountingPeriod, currentUser, () => LoadJournalEntriesForTransferDocumentAsync(existing.OrganizationId, existing));

        var unresolved = await CheckTransferForSaveAsync(transfer);
        if (unresolved.Count > 0)
        {
            var validationMessage = string.Join(" ", unresolved);
            LogApplicationDiagnostic("UpdateTransfer", validationMessage, organizationId: transfer.OrganizationId, officeId: transfer.OfficeId);
            throw new Exception(validationMessage);
        }

        try
        {
            await _accountingRepository.UpdateTransferAsync(transfer);

            var freshTransfer = await _accountingRepository.GetTransferByIdAsync(transfer.TransferId, transfer.OrganizationId)
                ?? throw new Exception("Transfer not found after update");

            await SyncDepositTransferIdsForTransferAsync(freshTransfer, currentUser);
            await TryReplaceJournalEntriesFromTransferAsync(freshTransfer, currentUser);
            await EnsureTransferPostingStatusComplianceAsync(freshTransfer, currentUser);

            return await _accountingRepository.GetTransferByIdAsync(freshTransfer.TransferId, freshTransfer.OrganizationId)
                ?? freshTransfer;
        }
        catch (Exception ex)
        {
            LogApplicationDiagnostic("UpdateTransfer", ex.Message, ex, transfer.OrganizationId, transfer.OfficeId);
            await TryRevertTransferUpdateAsync(existing, currentUser);
            throw;
        }
    }

    public async Task<Transfer> PostTransferReportAsync(Guid transferId, Guid organizationId, Guid currentUser)
    {
        if (transferId == Guid.Empty)
            throw new ArgumentException("TransferId is required");

        var transfer = await _accountingRepository.GetTransferByIdAsync(transferId, organizationId)
            ?? throw new Exception("Transfer not found");

        if (!transfer.IsActive)
            throw new InvalidOperationException("This transfer is inactive and cannot be posted.");

        if (transfer.PostingStatusId == (int)PostingStatus.HardClosed)
            throw new InvalidOperationException("This transfer is hard closed and cannot be posted.");

        if (transfer.PostingStatusId == (int)PostingStatus.SoftClosed)
            throw new InvalidOperationException("This transfer is soft closed and cannot be posted.");

        if (transfer.HasBeenTransfered)
            throw new InvalidOperationException("This transfer has already been posted.");

        ValidateTransferForJournalEntry(transfer);

        var (chartOfAccounts, accountingOffice) = await LoadAccountContextAsync(transfer.OrganizationId, transfer.OfficeId);
        var escrowDepositAccountId = GetDefaultEscrowDepositAccount(chartOfAccounts, transfer.OfficeId, accountingOffice);
        if (escrowDepositAccountId <= 0)
            throw new Exception("Default escrow deposit account is not configured for this office");

        var originalBankAccountId = transfer.BankAccountId;
        var originalHasBeenTransfered = transfer.HasBeenTransfered;
        try
        {
            transfer.BankAccountId = escrowDepositAccountId;
            transfer.ModifiedBy = currentUser;
            await _accountingRepository.UpdateTransferAsync(transfer);

            var refreshedTransfer = await _accountingRepository.GetTransferByIdAsync(transferId, organizationId)
                ?? throw new Exception("Transfer not found after update");

            await TryReplaceJournalEntriesFromTransferAsync(refreshedTransfer, currentUser);

            refreshedTransfer = await _accountingRepository.GetTransferByIdAsync(transferId, organizationId)
                ?? throw new Exception("Transfer not found after journal entry refresh");

            var transferJournalEntries = await GetJournalEntriesForSourceAsync(
                refreshedTransfer.OrganizationId,
                refreshedTransfer.OfficeId,
                SourceType.Transfer,
                transferId);
            if (!transferJournalEntries.Any(entry => entry.JournalEntryId != Guid.Empty))
                throw new Exception("Unable to create transfer journal entry");

            refreshedTransfer.HasBeenTransfered = true;
            refreshedTransfer.ModifiedBy = currentUser;
            await _accountingRepository.UpdateTransferAsync(refreshedTransfer);

            return await _accountingRepository.GetTransferByIdAsync(transferId, organizationId)
                ?? refreshedTransfer;
        }
        catch
        {
            transfer.BankAccountId = originalBankAccountId;
            transfer.HasBeenTransfered = originalHasBeenTransfered;
            transfer.ModifiedBy = currentUser;
            await TryRevertTransferUpdateAsync(transfer, currentUser);
            throw;
        }
    }

    public async Task DeleteTransferAsync(Guid transferId, Guid organizationId, Guid currentUser)
    {
        if (transferId == Guid.Empty)
            throw new ArgumentException("TransferId is required.", nameof(transferId));

        var transfer = await _accountingRepository.GetTransferByIdAsync(transferId, organizationId);
        if (transfer == null)
            throw new Exception("Transfer record not found");

        await ClearTransferDocumentLinksAsync(transfer.OrganizationId, transfer.TransferId, currentUser);
        await _accountingRepository.ClearDepositTransferIdsByTransferIdAsync(
            transfer.OrganizationId,
            transfer.TransferId,
            currentUser);
        await DeleteJournalEntriesForTransferAsync(transfer);
        await _accountingRepository.DeleteTransferByIdAsync(transferId, organizationId, currentUser);
    }

    private async Task TryDeleteIncompleteTransferAsync(Guid transferId, Guid organizationId, Guid currentUser)
    {
        try
        {
            var transfer = await _accountingRepository.GetTransferByIdAsync(transferId, organizationId);
            if (transfer == null)
                return;

            await DeleteTransferAsync(transferId, organizationId, currentUser);
        }
        catch
        {
            // Keep the original create failure.
        }
    }

    private async Task TryRevertTransferUpdateAsync(Transfer existing, Guid currentUser)
    {
        try
        {
            existing.ModifiedBy = currentUser;
            await _accountingRepository.UpdateTransferAsync(existing);
            await SyncDepositTransferIdsForTransferAsync(existing, currentUser);
            await TryReplaceJournalEntriesFromTransferAsync(existing, currentUser);
        }
        catch
        {
            // Keep the original update failure.
        }
    }

    #endregion
}
