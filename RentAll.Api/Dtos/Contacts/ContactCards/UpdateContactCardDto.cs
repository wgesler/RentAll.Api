namespace RentAll.Api.Dtos.Contacts.ContactCards;

public class UpdateContactCardDto
{
    public int ContactCardId { get; set; }
    public int CardTypeId { get; set; }
    public string CardName { get; set; } = string.Empty;
    public string CardNumber { get; set; } = string.Empty;

    public (bool IsValid, string? ErrorMessage) IsValid(int? routeContactCardId = null)
    {
        if (ContactCardId <= 0)
            return (false, "Card is required.");

        if (routeContactCardId.HasValue && ContactCardId != routeContactCardId.Value)
            return (false, "Please select a valid card.");

        if (!Enum.IsDefined(typeof(CardType), CardTypeId))
            return (false, "Please select a valid card type.");

        if (string.IsNullOrWhiteSpace(CardName))
            return (false, "Card name is required.");

        return (true, null);
    }

    public ContactCard ToModel(Guid organizationId, int officeId)
    {
        return new ContactCard
        {
            ContactCardId = ContactCardId,
            OrganizationId = organizationId,
            OfficeId = officeId,
            CardTypeId = CardTypeId,
            CardName = CardName,
            CardNumber = CardNumber
        };
    }
}
