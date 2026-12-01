namespace RentAll.Infrastructure.Entities.Contacts;

public class ContactCardEntity
{
    public int ContactCardId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public int CardTypeId { get; set; }
    public string CardName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public byte[]? CardNumber { get; set; }
    public string LastFour { get; set; } = string.Empty;
    public string? ExpirationDate { get; set; }
    public int? NumberConsentId { get; set; }
    public bool IsExternallyStored { get; set; }
    public int? ChartOfAccountId { get; set; }
    public Guid? ContactId { get; set; }
    public bool IsDefault { get; set; }
    public bool DisableSurcharge { get; set; }
}
