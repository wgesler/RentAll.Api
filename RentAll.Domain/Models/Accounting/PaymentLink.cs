namespace RentAll.Domain.Models.Accounting;

/// <summary>A payment request sent by email; the link carries Token instead of the reservation id.</summary>
public class PaymentLink
{
    public int PaymentLinkId { get; set; }
    public string Token { get; set; } = string.Empty;
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    /// <summary>The contact's current or next reservation when the link was sent; null: card on file only.</summary>
    public Guid? ReservationId { get; set; }
    /// <summary>Who the link is for (set on every new link). Null only on older links: the reservation's first contact.</summary>
    public Guid? ContactId { get; set; }
    public DateTimeOffset ExpiresOn { get; set; }
    public DateTimeOffset? CompletedOn { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
}
