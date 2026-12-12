using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Managers;

public interface IJournalEntrySyncJobManager
{
    bool IsDocumentTypeSyncSupported(string? syncType);
    string StartDocumentTypeSync(Guid organizationId, string officeIds, Guid currentUser, string? syncType, Guid[]? documentIds, int? paymentKindId, bool healthFix);
    string StartDocumentLinksRepair(Guid organizationId, string officeIds, Guid currentUser);
    JournalEntrySyncJobStatus? GetJobStatus(string jobId);
    void QueueOwnerApSoftCloseAfterOwnerStatementMonthClose(Guid organizationId, DateOnly? startDate, DateOnly endDate, IReadOnlyList<OwnerStatementMonthCloseLine> lines, Guid currentUser);
}
