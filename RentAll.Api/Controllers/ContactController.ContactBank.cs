using RentAll.Api.Dtos.Contacts;
using RentAll.Api.Dtos.Contacts.ContactBanks;

namespace RentAll.Api.Controllers;

public partial class ContactController
{
    #region Contact Bank Private Methods
    private async Task AttachContactBankAsync(ContactResponseDto response, Contact contact)
    {
        if (contact.ContactBankId is not > 0)
            return;

        var bank = await _contactRepository.GetContactBankByIdAsync(contact.ContactBankId.Value, contact.OrganizationId, contact.OfficeId);
        if (bank == null)
            return;

        response.ContactBankId = bank.ContactBankId;
        response.ContactBank = new ContactBankResponseDto(bank);
    }
    #endregion
}
