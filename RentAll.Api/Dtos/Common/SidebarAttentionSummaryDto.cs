namespace RentAll.Api.Dtos.Common;

public sealed record SidebarAttentionSummaryDto(
    long AssignedTicketCount,
    long NewLeadCount,
    int SecurityDepositCount,
    long PendingReceiptDraftCount);
