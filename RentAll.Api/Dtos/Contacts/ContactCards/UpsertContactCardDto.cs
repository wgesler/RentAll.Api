namespace RentAll.Api.Dtos.Contacts.ContactCards;

public class UpsertContactCardDto
{
    public int? ContactCardId { get; set; }
    public int CardTypeId { get; set; }
    public string CardName { get; set; } = string.Empty;
    public string CardNumber { get; set; } = string.Empty;

    public bool IsEmpty() => string.IsNullOrWhiteSpace(CardName) && string.IsNullOrWhiteSpace(CardNumber);

    public ContactCard ToModel(Guid organizationId, int officeId) => new()
    {
        ContactCardId = ContactCardId ?? 0,
        OrganizationId = organizationId,
        OfficeId = officeId,
        CardTypeId = CardTypeId,
        CardName = CardName,
        CardNumber = CardNumber
    };

    public (bool IsValid, string? ErrorMessage) IsValid(bool requireCardNumber)
    {
        if (IsEmpty())
            return (true, null);

        if (!Enum.IsDefined(typeof(CardType), CardTypeId))
            return (false, "Please select a valid card type.");

        if (string.IsNullOrWhiteSpace(CardName))
            return (false, "Card name is required.");

        if (requireCardNumber && string.IsNullOrWhiteSpace(CardNumber))
            return (false, "Card number is required.");

        return (true, null);
    }
}
