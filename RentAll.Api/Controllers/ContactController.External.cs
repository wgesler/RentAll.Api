using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Contacts;
using RentAll.Api.Services;
using RentAll.Domain.Constants;
using System.Text.Json;

namespace RentAll.Api.Controllers;

public partial class ContactController
{
    private const int MaxExternalContactsPerRequest = 50;

    [AllowAnonymous]
    [HttpPost("external")]
    public async Task<IActionResult> UpsertExternalContacts([FromBody] JsonElement body)
    {
        var (parsed, context, contacts, parseError) = TryParseExternalContacts(body);
        if (!parsed || context == null || contacts == null)
            return BadRequest(parseError ?? "Invalid request data");

        var organizationAccessError = await ValidateExternalContactOrganizationAccessAsync(context.OrganizationId);
        if (organizationAccessError != null)
            return organizationAccessError;

        var accessError = await ValidateExternalContactAccessAsync(context.OrganizationId, context.OfficeId);
        if (accessError != null)
            return accessError;

        var partnerError = await ValidateExternalContactPartnerAsync(context.OrganizationId, context.PartnerVendorId);
        if (partnerError != null)
            return partnerError;

        var response = new ExternalContactBatchResponseDto();
        foreach (var intakeItem in contacts)
        {
            var contact = intakeItem.Contact;
            var item = new ExternalContactBatchItemResultDto
            {
                Index = intakeItem.Index,
                Email = intakeItem.Email,
                ExternalRefNo = intakeItem.ExternalRefNo,
                Contact = contact == null ? null : ExternalContactResultDto.FromRequest(contact)
            };

            // One bad contact does not fail the batch: it comes back as a failed item.
            if (contact == null || intakeItem.ErrorMessage != null)
            {
                item.Success = false;
                item.ErrorMessage = intakeItem.ErrorMessage ?? "Invalid contact data";
            }
            else
            {
                try
                {
                    var result = await _externalPropertyOwnerContactResolver.UpsertContactAsync(contact, context.OrganizationId, context.OfficeId, SystemUserId, $"Contacts[{intakeItem.Index}]");
                    item.Success = result.Success;
                    item.Updated = result.Updated;
                    item.ErrorMessage = result.ErrorMessage;
                    item.ContactCode = result.Contact?.ContactCode;
                    if (!string.IsNullOrWhiteSpace(result.Contact?.ExternalRefNo))
                        item.ExternalRefNo = result.Contact.ExternalRefNo.Trim();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[ExternalContactTrace] Error upserting contact {Email}", item.Email);
                    item.Success = false;
                    item.ErrorMessage = "An error occurred while saving the contact";
                }
            }

            await _propertyUploadLogManager.LogExternalApiAttemptAsync(
                new ExternalPropertyApiAttemptLog
                {
                    OrganizationId = context.OrganizationId,
                    OfficeId = context.OfficeId,
                    VendorId = context.PartnerVendorId,
                    EventType = PropertyUploadLogEvents.ContactUpsert,
                    Operation = PropertyUploadLogOperations.UpsertContact,
                    Detail = item.Success
                        ? $"{(item.Updated ? "Updated" : "Created")} contact {item.ContactCode} {item.Email}."
                        : item.ErrorMessage
                },
                item.Success ? StatusCodes.Status200OK : StatusCodes.Status400BadRequest,
                item.ErrorMessage);

            response.Results.Add(item);
        }

        response.SuccessCount = response.Results.Count(result => result.Success);
        response.FailureCount = response.Results.Count - response.SuccessCount;
        return Ok(response);
    }

    [AllowAnonymous]
    [HttpGet("external")]
    public async Task<IActionResult> GetExternalContactsAsync([FromQuery] ExternalContactExportQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        var accessError = await ValidateExternalContactAccessAsync(query.OrganizationId, query.OfficeId);
        if (accessError != null)
            return accessError;

        try
        {
            var contacts = await LoadExternalContactsAsync(query.OrganizationId, query.OfficeId);
            return Ok(ToExternalContactListResponse(query, contacts));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting external contacts. OrganizationId={OrganizationId}, OfficeId={OfficeId}", query.OrganizationId, query.OfficeId);
            return ServerError("An error occurred while retrieving contacts");
        }
    }

    [AllowAnonymous]
    // .../external/{externalRefNo}: lookup by the client's externalRefNo only.
    [HttpGet("external/{externalRefNo}")]
    public async Task<IActionResult> GetExternalContactByRefNoAsync(string externalRefNo, [FromQuery] ExternalContactExportQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        if (string.IsNullOrWhiteSpace(externalRefNo))
            return BadRequest("ExternalRefNo is required");

        var accessError = await ValidateExternalContactAccessAsync(query.OrganizationId, query.OfficeId);
        if (accessError != null)
            return accessError;

        try
        {
            var lookup = externalRefNo.Trim();
            var contacts = await LoadExternalContactsAsync(query.OrganizationId, query.OfficeId);
            var matches = contacts.Where(contact =>
                string.Equals(contact.ExternalRefNo?.Trim(), lookup, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count == 0)
                return NotFound("Contact not found");

            return Ok(ToExternalContactListResponse(query, matches));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting external contact. OrganizationId={OrganizationId}, OfficeId={OfficeId}, Lookup={Lookup}", query.OrganizationId, query.OfficeId, externalRefNo);
            return ServerError("An error occurred while retrieving the contact");
        }
    }

    // .../code/{contactCode}: lookup by RentAll's contactCode.
    [AllowAnonymous]
    [HttpGet("code/{contactCode}")]
    public async Task<IActionResult> GetExternalContactByCodeAsync(string contactCode, [FromQuery] ExternalContactExportQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        if (string.IsNullOrWhiteSpace(contactCode))
            return BadRequest("ContactCode is required");

        var accessError = await ValidateExternalContactAccessAsync(query.OrganizationId, query.OfficeId);
        if (accessError != null)
            return accessError;

        try
        {
            var lookup = contactCode.Trim();
            var contacts = await LoadExternalContactsAsync(query.OrganizationId, query.OfficeId);
            var matches = contacts.Where(contact => string.Equals(contact.ContactCode?.Trim(), lookup, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count == 0)
                return NotFound("Contact not found");

            return Ok(ToExternalContactListResponse(query, matches));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting external contact by code. OrganizationId={OrganizationId}, OfficeId={OfficeId}, ContactCode={ContactCode}", query.OrganizationId, query.OfficeId, contactCode);
            return ServerError("An error occurred while retrieving the contact");
        }
    }

    private async Task<List<Contact>> LoadExternalContactsAsync(Guid organizationId, int officeId)
    {
        var contacts = await _contactRepository.GetExternalContactsByOfficeAsync(organizationId, officeId);
        return contacts.Where(ExternalContactResponseDto.IsExportable).ToList();
    }

    private static ExternalContactListResponseDto ToExternalContactListResponse(ExternalContactExportQueryDto query, IEnumerable<Contact> contacts)
    {
        return new ExternalContactListResponseDto
        {
            OrganizationId = query.OrganizationId,
            OfficeId = query.OfficeId,
            Contacts = contacts.Select(ExternalContactResponseDto.FromContact).ToList()
        };
    }

    private sealed record ExternalContactIntakeItem(int Index, string Email, string? ExternalRefNo, ExternalPropertyContactDto? Contact, string? ErrorMessage);

    // Request-level problems fail the request; a bad contact becomes a failed item and the rest still load.
    private static (bool Success, ExternalPropertyIntakeContext? Context, List<ExternalContactIntakeItem>? Contacts, string? ErrorMessage) TryParseExternalContacts(JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object)
            return (false, null, null, "Contact data is required");

        var errors = new List<string>();
        ExternalPropertyIntakeJson.CollectIntakeContextErrors(body, errors, out var context);

        var contacts = new List<ExternalContactIntakeItem>();
        if (!ExternalPropertyIntakeJson.TryGetProperty(body, "contacts", out var contactsElement))
            errors.Add("Contacts must contain at least one item");
        else if (contactsElement.ValueKind != JsonValueKind.Array)
            errors.Add(contactsElement.ValueKind == JsonValueKind.Object
                ? "Contacts must be a JSON array. Received a single object; wrap the contact in an array."
                : $"Contacts must be a JSON array. Received {ExternalPropertyIntakeErrors.Describe(contactsElement)}.");
        else if (contactsElement.GetArrayLength() == 0)
            errors.Add("Contacts must contain at least one item");
        else if (contactsElement.GetArrayLength() > MaxExternalContactsPerRequest)
            errors.Add($"Contacts cannot exceed {MaxExternalContactsPerRequest} items per request");
        else
        {
            var index = 0;
            foreach (var contactElement in contactsElement.EnumerateArray())
            {
                contacts.Add(ParseExternalContactItem(contactElement, index));
                index++;
            }
        }

        if (errors.Count > 0 || context == null)
            return (false, context, null, errors.Count > 0 ? ExternalPropertyIntakeErrors.Join(errors) : "Invalid request data");

        return (true, context, contacts, null);
    }

    private static ExternalContactIntakeItem ParseExternalContactItem(JsonElement contactElement, int index)
    {
        var prefix = $"Contacts[{index}]";
        var email = ReadContactString(contactElement, "email") ?? string.Empty;
        var externalRefNo = ReadContactString(contactElement, "externalRefNo");
        var itemErrors = new List<string>();
        ExternalPropertyIntakeErrors.CollectContactElement(contactElement, prefix, itemErrors, namesByEntityType: true);
        if (itemErrors.Count > 0)
            return new ExternalContactIntakeItem(index, email, externalRefNo, null, ExternalPropertyIntakeErrors.Join(itemErrors));

        try
        {
            var contact = ExternalPropertyIntakeJson.DeserializeContact(contactElement);
            itemErrors.AddRange(contact.CollectErrors(prefix, byEntityType: true));
            return new ExternalContactIntakeItem(index, email, externalRefNo, contact, itemErrors.Count > 0 ? ExternalPropertyIntakeErrors.Join(itemErrors) : null);
        }
        catch (JsonException ex)
        {
            return new ExternalContactIntakeItem(index, email, externalRefNo, null, ExternalPropertyIntakeErrors.FromJsonException(ex, contactElement, prefix));
        }
    }

    private static string? ReadContactString(JsonElement contactElement, string name)
    {
        if (contactElement.ValueKind != JsonValueKind.Object || !ExternalPropertyIntakeJson.TryGetProperty(contactElement, name, out var value) || value.ValueKind != JsonValueKind.String)
            return null;

        var text = value.GetString()?.Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private async Task<IActionResult?> ValidateExternalContactOrganizationAccessAsync(Guid organizationId)
    {
        var organization = await _organizationRepository.GetOrganizationByIdAsync(organizationId);
        if (organization == null)
            return BadRequest("Invalid OrganizationId");

        if (!await _externalApiKeyService.IsApiKeyValidAsync(Request.Headers["X-Api-Key"].FirstOrDefault(), organization.GetExternalPropertyKeyVaultSecretName()))
            return Unauthorized("Invalid API key");

        SetApplicationLogContext(organizationId, null);
        return null;
    }

    private async Task<IActionResult?> ValidateExternalContactAccessAsync(Guid organizationId, int officeId)
    {
        var organizationError = await ValidateExternalContactOrganizationAccessAsync(organizationId);
        if (organizationError != null)
            return organizationError;

        var office = await _organizationRepository.GetOfficeByIdAsync(officeId, organizationId);
        if (office == null)
            return BadRequest("Invalid OfficeId for OrganizationId");

        SetApplicationLogContext(organizationId, officeId);
        return null;
    }

    private async Task<IActionResult?> ValidateExternalContactPartnerAsync(Guid organizationId, Guid partnerVendorId)
    {
        if (partnerVendorId == Guid.Empty)
            return BadRequest("VendorId is required");

        var partner = await _contactRepository.GetContactByIdsAsync(partnerVendorId, organizationId);
        if (partner == null || partner.EntityType != EntityType.Vendor)
            return BadRequest("Invalid VendorId");

        return null;
    }
}
