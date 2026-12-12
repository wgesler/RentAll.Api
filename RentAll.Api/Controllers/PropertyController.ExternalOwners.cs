using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Contacts;
using RentAll.Api.Services;
using RentAll.Domain.Constants;
using System.Text.Json;

namespace RentAll.Api.Controllers;

public partial class PropertyController
{
    private const int MaxExternalOwnersPerRequest = 50;

    [AllowAnonymous]
    [HttpPost("owners/external")]
    public async Task<IActionResult> UpsertExternalOwners([FromBody] JsonElement body)
    {
        var (ownersParsed, context, owners, ownersError) = TryParseExternalOwners(body);
        if (!ownersParsed || context == null || owners == null)
            return await RejectExternalPropertyRequestAsync(body, PropertyUploadLogOperations.UpsertOwner, PropertyUploadLogEvents.OwnerUpsert, ownersError ?? "Invalid request data", context);

        var organizationAccessError = await ValidateExternalPropertyOrganizationAccessAsync(context.OrganizationId);
        if (organizationAccessError != null)
            return organizationAccessError;

        var accessError = await ValidateExternalPropertyAccessAsync(context.OrganizationId, context.OfficeId);
        if (accessError != null)
            return accessError;

        var partnerError = await ValidateExternalPropertyPartnerAsync(context.OrganizationId, context.PartnerVendorId);
        if (partnerError != null)
            return partnerError;

        var response = new ExternalOwnerBatchResponseDto();
        foreach (var intakeItem in owners)
        {
            var index = intakeItem.Index;
            var owner = intakeItem.Owner;
            var item = new ExternalOwnerBatchItemResultDto
            {
                Index = index,
                Email = intakeItem.Email,
                ExternalRefNo = intakeItem.ExternalRefNo,
                Owner = owner == null ? null : ExternalOwnerResultDto.FromRequest(owner)
            };

            // One bad owner does not fail the batch: it comes back as a failed item.
            if (owner == null || intakeItem.ErrorMessage != null)
            {
                item.Success = false;
                item.ErrorMessage = intakeItem.ErrorMessage ?? "Invalid owner data";
            }
            else
            {
                try
                {
                    var result = await _externalPropertyOwnerContactResolver.UpsertOwnerAsync(
                        owner,
                        context.OrganizationId,
                        context.OfficeId,
                        SystemUserId,
                        $"Owners[{index}]");

                    item.Success = result.Success;
                    item.Updated = result.Updated;
                    item.ExternalRefNo = string.IsNullOrWhiteSpace(result.Contact?.ExternalRefNo)
                        ? item.ExternalRefNo
                        : result.Contact.ExternalRefNo.Trim();
                    item.ContactCode = result.Contact?.ContactCode;
                    item.ErrorMessage = result.ErrorMessage;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[ExternalOwnerTrace] Error upserting owner {Email}", item.Email);
                    item.Success = false;
                    item.ErrorMessage = "An error occurred while saving the owner";
                }
            }

            await _propertyUploadLogManager.LogExternalApiAttemptAsync(
                new ExternalPropertyApiAttemptLog
                {
                    OrganizationId = context.OrganizationId,
                    OfficeId = context.OfficeId,
                    VendorId = context.PartnerVendorId,
                    EventType = PropertyUploadLogEvents.OwnerUpsert,
                    Operation = PropertyUploadLogOperations.UpsertOwner,
                    Detail = item.Success
                        ? $"{(item.Updated ? "Updated" : "Created")} owner {item.ContactCode} {item.Email}."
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
    [HttpGet("owners/external")]
    public async Task<IActionResult> GetExternalOwnersAsync([FromQuery] ExternalContactExportQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        var accessError = await ValidateExternalPropertyAccessAsync(query.OrganizationId, query.OfficeId);
        if (accessError != null)
            return accessError;

        try
        {
            var owners = await LoadExternalOwnersAsync(query.OrganizationId, query.OfficeId);
            return Ok(ToExternalOwnerListResponse(query, owners));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting external owners. OrganizationId={OrganizationId}, OfficeId={OfficeId}", query.OrganizationId, query.OfficeId);
            return ServerError("An error occurred while retrieving owners");
        }
    }

    // .../external/{externalRefNo}: lookup by the client's externalRefNo only.
    [AllowAnonymous]
    [HttpGet("owners/external/{externalRefNo}")]
    public async Task<IActionResult> GetExternalOwnerAsync(string externalRefNo, [FromQuery] ExternalContactExportQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        if (string.IsNullOrWhiteSpace(externalRefNo))
            return BadRequest("ExternalRefNo is required");

        var accessError = await ValidateExternalPropertyAccessAsync(query.OrganizationId, query.OfficeId);
        if (accessError != null)
            return accessError;

        try
        {
            var lookup = externalRefNo.Trim();
            var owners = await LoadExternalOwnersAsync(query.OrganizationId, query.OfficeId);
            var matches = owners.Where(owner =>
                string.Equals(owner.ExternalRefNo?.Trim(), lookup, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count == 0)
                return NotFound("Owner not found");

            return Ok(ToExternalOwnerListResponse(query, matches));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting external owner. OrganizationId={OrganizationId}, OfficeId={OfficeId}, Lookup={Lookup}", query.OrganizationId, query.OfficeId, externalRefNo);
            return ServerError("An error occurred while retrieving the owner");
        }
    }

    // .../code/{contactCode}: lookup by RentAll's contactCode.
    [AllowAnonymous]
    [HttpGet("owners/code/{contactCode}")]
    public async Task<IActionResult> GetExternalOwnerByCodeAsync(string contactCode, [FromQuery] ExternalContactExportQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        if (string.IsNullOrWhiteSpace(contactCode))
            return BadRequest("ContactCode is required");

        var accessError = await ValidateExternalPropertyAccessAsync(query.OrganizationId, query.OfficeId);
        if (accessError != null)
            return accessError;

        try
        {
            var lookup = contactCode.Trim();
            var owners = await LoadExternalOwnersAsync(query.OrganizationId, query.OfficeId);
            var matches = owners.Where(owner => string.Equals(owner.ContactCode?.Trim(), lookup, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count == 0)
                return NotFound("Owner not found");

            return Ok(ToExternalOwnerListResponse(query, matches));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting external owner by code. OrganizationId={OrganizationId}, OfficeId={OfficeId}, ContactCode={ContactCode}", query.OrganizationId, query.OfficeId, contactCode);
            return ServerError("An error occurred while retrieving the owner");
        }
    }

    // Active owners only; same shape as Contact GET (no bank, card or SSN/EIN data).
    private async Task<List<Contact>> LoadExternalOwnersAsync(Guid organizationId, int officeId)
    {
        var contacts = await _contactRepository.GetExternalContactsByOfficeAsync(organizationId, officeId);
        return contacts.Where(contact => contact.IsActive && contact.EntityType == EntityType.Owner).ToList();
    }

    private static ExternalOwnerListResponseDto ToExternalOwnerListResponse(ExternalContactExportQueryDto query, IEnumerable<Contact> owners)
    {
        return new ExternalOwnerListResponseDto
        {
            OrganizationId = query.OrganizationId,
            OfficeId = query.OfficeId,
            Owners = owners.Select(ExternalContactResponseDto.FromContact).ToList()
        };
    }

    private sealed record ExternalOwnerIntakeItem(int Index, string Email, string? ExternalRefNo, ExternalPropertyContactDto? Owner, string? ErrorMessage);

    // Request-level problems fail the request; a bad owner becomes a failed item and the rest still load.
    private static (bool Success, ExternalPropertyIntakeContext? Context, List<ExternalOwnerIntakeItem>? Owners, string? ErrorMessage) TryParseExternalOwners(JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object)
            return (false, null, null, "Owner data is required");

        var errors = new List<string>();
        ExternalPropertyIntakeJson.CollectIntakeContextErrors(body, errors, out var context);

        var owners = new List<ExternalOwnerIntakeItem>();
        if (!ExternalPropertyIntakeJson.TryGetProperty(body, "owners", out var ownersElement))
            errors.Add("Owners must contain at least one item");
        else if (ownersElement.ValueKind != JsonValueKind.Array)
            errors.Add(ownersElement.ValueKind == JsonValueKind.Object
                ? "Owners must be a JSON array. Received a single object; wrap the owner in an array."
                : $"Owners must be a JSON array. Received {ExternalPropertyIntakeErrors.Describe(ownersElement)}.");
        else if (ownersElement.GetArrayLength() == 0)
            errors.Add("Owners must contain at least one item");
        else if (ownersElement.GetArrayLength() > MaxExternalOwnersPerRequest)
            errors.Add($"Owners cannot exceed {MaxExternalOwnersPerRequest} items per request");
        else
        {
            var index = 0;
            foreach (var ownerElement in ownersElement.EnumerateArray())
            {
                owners.Add(ParseExternalOwnerItem(ownerElement, index));
                index++;
            }
        }

        if (errors.Count > 0 || context == null)
            return (false, context, null, errors.Count > 0 ? ExternalPropertyIntakeErrors.Join(errors) : "Invalid request data");

        return (true, context, owners, null);
    }

    private static ExternalOwnerIntakeItem ParseExternalOwnerItem(JsonElement ownerElement, int index)
    {
        var prefix = $"Owners[{index}]";
        var email = ReadOwnerString(ownerElement, "email") ?? string.Empty;
        var externalRefNo = ReadOwnerString(ownerElement, "externalRefNo");
        var itemErrors = new List<string>();
        ExternalPropertyIntakeErrors.CollectContactElement(ownerElement, prefix, itemErrors, ownerOnly: true);
        if (itemErrors.Count > 0)
            return new ExternalOwnerIntakeItem(index, email, externalRefNo, null, ExternalPropertyIntakeErrors.Join(itemErrors));

        try
        {
            var owner = ExternalPropertyIntakeJson.DeserializeContact(WithoutEntityTypeId(ownerElement));
            owner.EntityTypeId = (int)EntityType.Owner;
            itemErrors.AddRange(owner.CollectErrors(prefix));
            return new ExternalOwnerIntakeItem(index, email, externalRefNo, owner, itemErrors.Count > 0 ? ExternalPropertyIntakeErrors.Join(itemErrors) : null);
        }
        catch (JsonException ex)
        {
            return new ExternalOwnerIntakeItem(index, email, externalRefNo, null, ExternalPropertyIntakeErrors.FromJsonException(ex, ownerElement, prefix));
        }
    }

    private static string? ReadOwnerString(JsonElement ownerElement, string name)
    {
        if (ownerElement.ValueKind != JsonValueKind.Object || !ExternalPropertyIntakeJson.TryGetProperty(ownerElement, name, out var value) || value.ValueKind != JsonValueKind.String)
            return null;

        var text = value.GetString()?.Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static JsonElement WithoutEntityTypeId(JsonElement ownerElement)
    {
        if (ownerElement.ValueKind != JsonValueKind.Object)
            return ownerElement;

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            foreach (var property in ownerElement.EnumerateObject())
            {
                if (string.Equals(property.Name, "entityTypeId", StringComparison.OrdinalIgnoreCase))
                    continue;

                property.WriteTo(writer);
            }

            writer.WriteEndObject();
        }

        using var document = JsonDocument.Parse(stream.ToArray());
        return document.RootElement.Clone();
    }
}
