using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

public partial class AccountingManager
{
    #region Check Print
    /// <summary>
    /// Gives each journal entry the next check number in order, starting at startingCheckNumber, then saves the next number
    /// on the bank account (when one is given) or on the accounting office. Stops at the first journal entry that is missing,
    /// in another office, or already has a check number (entries before it keep their new numbers).
    /// </summary>
    public async Task<CheckNumberAssignmentResult> AssignCheckNumbersAsync(Guid organizationId, int officeId, int? bankAccountId, int startingCheckNumber, IEnumerable<Guid> journalEntryIds, Guid currentUser)
    {
        var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(organizationId, officeId);
        if (accountingOffice == null)
            return CheckNumberAssignmentResult.NotFound("Accounting office not found");

        var distinctJournalEntryIds = journalEntryIds.Distinct().ToList();
        var assignments = new List<CheckNumberAssignment>();
        var nextCheckNumber = startingCheckNumber;

        foreach (var journalEntryId in distinctJournalEntryIds)
        {
            var journalEntry = await _journalEntryRepository.GetJournalEntryByIdAsync(journalEntryId, organizationId);
            if (journalEntry == null)
                return CheckNumberAssignmentResult.Invalid($"Journal entry not found: {journalEntryId}");

            if (journalEntry.OfficeId != officeId)
                return CheckNumberAssignmentResult.Invalid($"Journal entry {journalEntryId} does not belong to office {officeId}");

            if (!string.IsNullOrWhiteSpace(journalEntry.CheckNumber))
                return CheckNumberAssignmentResult.Invalid($"Journal entry {journalEntryId} already has check number {journalEntry.CheckNumber}");

            var checkNumber = nextCheckNumber.ToString();
            await _journalEntryRepository.UpdateJournalEntryCheckNumberByIdAsync(
                journalEntryId,
                organizationId,
                checkNumber,
                currentUser);

            assignments.Add(new CheckNumberAssignment(journalEntryId, checkNumber));
            nextCheckNumber += 1;
        }

        if (bankAccountId is > 0)
        {
            var bank = await _accountingRepository.GetBankAccountByIdAsync(bankAccountId.Value, organizationId, officeId);
            if (bank == null)
                return CheckNumberAssignmentResult.NotFound("Bank not found");

            bank.CurrentCheckNumber = nextCheckNumber;
            bank.ModifiedBy = currentUser;
            await _accountingRepository.UpdateBankAccountByIdAsync(bank);
        }
        else
        {
            await _organizationRepository.UpdateAccountingOfficeCheckNumberByIdAsync(
                organizationId,
                officeId,
                nextCheckNumber,
                currentUser);
        }

        return new CheckNumberAssignmentResult { Assignments = assignments, NextCheckNumber = nextCheckNumber };
    }
    #endregion
}
