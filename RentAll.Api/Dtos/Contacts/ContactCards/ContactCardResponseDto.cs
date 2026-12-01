namespace RentAll.Api.Dtos.Contacts.ContactCards;

public class ContactCardResponseDto
{
    public int ContactCardId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public int CardTypeId { get; set; }
    public string CardName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string LastFour { get; set; } = string.Empty;
    public string? ExpirationDate { get; set; }
    public bool HasNumberConsent { get; set; }
    public bool IsExternallyStored { get; set; }
    /// <summary>The contact's default card, used for charges when the reservation has none of its own.</summary>
    public bool IsDefault { get; set; }
    public bool DisableSurcharge { get; set; }

    public ContactCardResponseDto(ContactCard card)
    {
        ContactCardId = card.ContactCardId;
        OrganizationId = card.OrganizationId;
        OfficeId = card.OfficeId;
        CardTypeId = card.CardTypeId;
        CardName = card.CardName;
        DisplayName = card.DisplayName;
        LastFour = card.LastFour;
        ExpirationDate = card.ExpirationDate;
        HasNumberConsent = card.NumberConsentId is > 0;
        IsExternallyStored = card.IsExternallyStored;
        IsDefault = card.IsDefault;
        DisableSurcharge = card.DisableSurcharge;
    }
}
