using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Properties.PropertyPhotos;
using RentAll.Api.Services;
using RentAll.Domain.Constants;
using RentAll.Domain.Helpers;
using RentAll.Domain.Models.Properties;
using System.Text.Json;

namespace RentAll.Api.Controllers;

public partial class PropertyController
{
    [AllowAnonymous]
    [HttpPost("external")]
    public async Task<IActionResult> CreateExternalProperty([FromBody] JsonElement body)
    {
        var (parsed, context, properties, parseError) = CreateExternalPropertyRequestDto.TryParseFromBody(body);
        if (!parsed || context == null || properties == null)
            return await RejectExternalPropertyRequestAsync(body, PropertyUploadLogOperations.CreateProperty, PropertyUploadLogEvents.PropertyCreate, parseError ?? "Invalid request data");

        var accessError = await CheckExternalPropertyAccessAsync(context.OrganizationId, context.OfficeId, context.PartnerVendorId);
        if (accessError != null)
            return accessError;

        return Ok(await ProcessExternalPropertyUpsertsAsync(context, properties, PropertyUploadLogOperations.CreateProperty));
    }

    [AllowAnonymous]
    [HttpPut("external")]
    public async Task<IActionResult> UpdateExternalProperty([FromBody] JsonElement body)
    {
        var (contextParsed, context, properties, parseError) = TryParseExternalPropertyUpdate(body);
        if (!contextParsed || context == null || properties == null)
            return await RejectExternalPropertyRequestAsync(body, PropertyUploadLogOperations.UpdateProperty, PropertyUploadLogEvents.PropertyUpdate, parseError ?? "Invalid request data", context);

        var accessError = await CheckExternalPropertyAccessAsync(context.OrganizationId, context.OfficeId, context.PartnerVendorId);
        if (accessError != null)
            return accessError;

        var response = new ExternalPropertyBatchResponseDto();
        for (var index = 0; index < properties.Count; index++)
        {
            var propertyBody = properties[index];
            var itemResult = new ExternalPropertyBatchItemResultDto { Index = index };

            var patchResult = await PatchExternalPropertyAsync(propertyBody, context, PropertyUploadLogOperations.UpdateProperty, index);
            await CompleteExternalPropertyAttemptAsync(
                patchResult.Success ? Ok(patchResult.Property) : BadRequest(patchResult.ErrorMessage ?? "Invalid request data"),
                patchResult.Attempt,
                patchResult.Detail ?? patchResult.ErrorMessage,
                patchResult.Property?.PropertyId);

            itemResult.PropertyCode = patchResult.PropertyCode;
            itemResult.Success = patchResult.Success;
            itemResult.Updated = patchResult.Success;
            itemResult.ErrorMessage = patchResult.ErrorMessage;
            itemResult.Property = patchResult.Success ? await BuildExternalPropertyResultAsync(context.OrganizationId, patchResult.PropertyCode) : null;
            itemResult.PhotoImport = patchResult.PhotoImport;
            itemResult.PhotoImportError = patchResult.PhotoImportError;

            if (patchResult.PhotoImport != null)
            {
                await CompleteExternalPropertyAttemptAsync(
                    Accepted(patchResult.PhotoImport),
                    new ExternalPropertyApiAttemptLog
                    {
                        OrganizationId = context.OrganizationId,
                        OfficeId = context.OfficeId,
                        VendorId = context.PartnerVendorId,
                        PropertyId = patchResult.Property?.PropertyId,
                        PropertyCode = patchResult.PropertyCode,
                        ImportId = patchResult.PhotoImport.ImportId,
                        EventType = PropertyUploadLogEvents.PhotoImportQueue,
                        Operation = PropertyUploadLogOperations.QueuePhotoImport
                    },
                    $"Queued {patchResult.PhotoImport.PhotoCount} photo URL(s). ImportId={patchResult.PhotoImport.ImportId}.",
                    patchResult.Property?.PropertyId);
            }

            response.Results.Add(itemResult);
        }

        response.SuccessCount = response.Results.Count(result => result.Success);
        response.FailureCount = response.Results.Count - response.SuccessCount;
        return Ok(response);
    }

    /// <summary>Saves each property on its own: invalid ones and failed saves come back as failed items; the rest are added or updated.</summary>
    private async Task<ExternalPropertyBatchResponseDto> ProcessExternalPropertyUpsertsAsync(
        ExternalPropertyIntakeContext context,
        IReadOnlyList<ExternalPropertyIntakeItem> items,
        string operation)
    {
        var response = new ExternalPropertyBatchResponseDto();
        foreach (var item in items)
        {
            var itemResult = new ExternalPropertyBatchItemResultDto
            {
                Index = item.Index,
                PropertyCode = item.PropertyCode
            };

            if (item.Property is not { } propertyDto)
            {
                var itemError = item.ErrorMessage ?? "Invalid request data";
                await LogExternalPropertyParseFailureAsync(item.Body, operation, PropertyUploadLogEvents.PropertyCreate, itemError, context);
                itemResult.Success = false;
                itemResult.ErrorMessage = itemError;
                response.Results.Add(itemResult);
                continue;
            }

            var upsertResult = await UpsertExternalPropertyAsync(propertyDto, context, operation);
            await CompleteExternalPropertyAttemptAsync(
                upsertResult.Success ? Ok(upsertResult.Property) : BadRequest(upsertResult.ErrorMessage ?? "Invalid request data"),
                upsertResult.Attempt,
                upsertResult.Detail ?? upsertResult.ErrorMessage,
                upsertResult.Property?.PropertyId);

            itemResult.Success = upsertResult.Success;
            itemResult.Updated = upsertResult.Updated;
            itemResult.ErrorMessage = upsertResult.ErrorMessage;
            itemResult.Property = upsertResult.Success ? await BuildExternalPropertyResultAsync(context.OrganizationId, upsertResult.Property?.PropertyCode) : null;
            itemResult.PhotoImport = upsertResult.PhotoImport;
            itemResult.PhotoImportError = upsertResult.PhotoImportError;

            if (upsertResult.PhotoImport != null)
            {
                await CompleteExternalPropertyAttemptAsync(
                    Accepted(upsertResult.PhotoImport),
                    new ExternalPropertyApiAttemptLog
                    {
                        OrganizationId = context.OrganizationId,
                        OfficeId = context.OfficeId,
                        VendorId = context.PartnerVendorId,
                        PropertyId = upsertResult.Property?.PropertyId,
                        PropertyCode = itemResult.PropertyCode,
                        ImportId = upsertResult.PhotoImport.ImportId,
                        EventType = PropertyUploadLogEvents.PhotoImportQueue,
                        Operation = PropertyUploadLogOperations.QueuePhotoImport
                    },
                    $"Queued {upsertResult.PhotoImport.PhotoCount} photo URL(s). ImportId={upsertResult.PhotoImport.ImportId}.",
                    upsertResult.Property?.PropertyId);
            }

            response.Results.Add(itemResult);
        }

        response.SuccessCount = response.Results.Count(result => result.Success);
        response.FailureCount = response.Results.Count - response.SuccessCount;
        return response;
    }

    private static (bool Success, ExternalPropertyIntakeContext? Context, List<JsonElement>? Properties, string? ErrorMessage) TryParseExternalPropertyUpdate(JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object)
            return (false, null, null, "Property data is required");

        var errors = new List<string>();
        ExternalPropertyIntakeJson.CollectIntakeContextErrors(body, errors, out var context);

        var (propertiesParsed, propertiesElement, propertiesError) = ExternalPropertyIntakeJson.TryParseRequiredPropertiesArray(body);
        if (!propertiesParsed)
        {
            errors.Add(propertiesError ?? "Properties must contain at least one item");
            return (false, context, null, ExternalPropertyIntakeErrors.Join(errors));
        }

        var properties = propertiesElement.EnumerateArray().ToList();
        if (properties.Count > CreateExternalPropertyRequestDto.MaxPropertiesPerRequest)
            errors.Add($"Properties cannot exceed {CreateExternalPropertyRequestDto.MaxPropertiesPerRequest} items per request");

        for (var index = 0; index < properties.Count; index++)
        {
            var prefix = $"Properties[{index}]";
            var propertyBody = properties[index].ValueKind == JsonValueKind.Object
                ? ExternalPropertyIntakeJson.StripRequestHeaderFields(properties[index])
                : properties[index];
            var itemErrors = ExternalPropertyIntakeErrors.CollectFromJson(propertyBody, prefix, requireCreateFields: false);
            CollectUpdatePropertyCode(propertyBody, prefix, itemErrors);

            var (agreementParsed, _, agreementReadError) = ExternalPropertyAgreementIntake.TryRead(propertyBody);
            if (!agreementParsed && !string.IsNullOrWhiteSpace(agreementReadError))
            {
                foreach (var line in agreementReadError.Split('\n'))
                {
                    if (line.Contains("must be >= 0", StringComparison.Ordinal)
                        || line.Contains("between 0 and 100", StringComparison.Ordinal)
                        || line.Contains("must sum to 100", StringComparison.Ordinal))
                        itemErrors.Add(ExternalPropertyIntakeErrors.Prefix(prefix, line));
                }
            }

            if (!itemErrors.Any(error => error.Contains(".photos", StringComparison.OrdinalIgnoreCase))
                && ExternalPropertyIntakeJson.TryParsePhotosField(propertyBody, out _, out var photosParseError)
                && !string.IsNullOrWhiteSpace(photosParseError))
                itemErrors.Add(ExternalPropertyIntakeErrors.Prefix(prefix, photosParseError));

            errors.AddRange(itemErrors);
        }

        if (errors.Count > 0 || context == null)
            return (false, context, null, errors.Count > 0 ? ExternalPropertyIntakeErrors.Join(errors) : "Invalid request data");

        return (true, context, properties, null);
    }

    private static void CollectUpdatePropertyCode(JsonElement propertyBody, string prefix, List<string> errors)
    {
        if (propertyBody.ValueKind != JsonValueKind.Object)
            return;

        if (!ExternalPropertyIntakeJson.TryGetProperty(propertyBody, "propertyCode", out var propertyCodeElement)
            || propertyCodeElement.ValueKind != JsonValueKind.String
            || string.IsNullOrWhiteSpace(propertyCodeElement.GetString()))
            errors.Add($"{prefix}.propertyCode is required.");
    }

    // The saved property as the client sees it on GET; never internal ids.
    private async Task<ExternalPropertyExportItemDto?> BuildExternalPropertyResultAsync(Guid organizationId, string? propertyCode)
    {
        if (string.IsNullOrWhiteSpace(propertyCode))
            return null;

        var property = await _propertyRepository.GetPropertyByCodeAsync(propertyCode, organizationId);
        if (property == null)
            return null;

        var propertyDto = ExternalPropertyExportItemDto.FromProperty(property);
        propertyDto.ApplyAgreement(await _propertyRepository.GetPropertyAgreementByPropertyIdAsync(property.PropertyId));
        return propertyDto;
    }

    private sealed record ExternalPropertyPatchResult(
        bool Success,
        string PropertyCode,
        PropertyResponseDto? Property,
        string? ErrorMessage,
        string? Detail,
        ExternalPropertyApiAttemptLog Attempt,
        ExternalPropertyPhotoImportCreatedResponseDto? PhotoImport = null,
        string? PhotoImportError = null);

    private async Task<ExternalPropertyPatchResult> PatchExternalPropertyAsync(JsonElement body, ExternalPropertyIntakeContext context, string operation, int index)
    {
        var prefix = $"Properties[{index}]";
        var propertyBody = body.ValueKind == JsonValueKind.Object
            ? ExternalPropertyIntakeJson.StripRequestHeaderFields(body)
            : body;
        var jsonErrors = ExternalPropertyIntakeErrors.CollectFromJson(propertyBody, prefix, requireCreateFields: false);
        var (keysParsed, keys, keysError) = ExternalPropertyIntakeJson.TryParsePropertyKeys(propertyBody, context);
        ExternalPropertyApiAttemptLog attempt = new ExternalPropertyApiAttemptLog
        {
            OrganizationId = context.OrganizationId,
            OfficeId = context.OfficeId,
            VendorId = context.PartnerVendorId,
            PropertyCode = keys?.PropertyCode,
            EventType = PropertyUploadLogEvents.PropertyUpdate,
            Operation = operation
        };

        if (!keysParsed || keys == null)
        {
            if (!string.IsNullOrWhiteSpace(keysError))
                jsonErrors.Insert(0, $"{prefix}: {keysError}");
            var keyError = jsonErrors.Count > 0 ? ExternalPropertyIntakeErrors.Join(jsonErrors) : (keysError ?? "Invalid request data");
            return new ExternalPropertyPatchResult(false, keys?.PropertyCode ?? string.Empty, null, keyError, keyError, attempt);
        }

        if (jsonErrors.Count > 0)
        {
            var jsonError = ExternalPropertyIntakeErrors.Join(jsonErrors);
            return new ExternalPropertyPatchResult(false, keys.PropertyCode, null, jsonError, jsonError, attempt);
        }

        var photosFieldPresent = ExternalPropertyIntakeJson.TryParsePhotosField(propertyBody, out var patchPhotos, out var photosParseError);
        if (photosParseError != null)
        {
            return new ExternalPropertyPatchResult(
                false,
                keys.PropertyCode,
                null,
                photosParseError,
                photosParseError,
                attempt);
        }

        var (agreementParsed, agreementValues, agreementReadError) = ExternalPropertyAgreementIntake.TryRead(propertyBody);
        if (!agreementParsed)
        {
            var prefixedAgreement = ExternalPropertyIntakeErrors.Prefix(prefix, agreementReadError);
            return new ExternalPropertyPatchResult(false, keys.PropertyCode, null, prefixedAgreement, prefixedAgreement, attempt);
        }

        try
        {
            var (existingProperty, isExactMatch, resolveError) = await ResolveExternalPropertyByKeysAsync(keys);
            if (resolveError != null)
            {
                return new ExternalPropertyPatchResult(
                    false,
                    keys.PropertyCode,
                    null,
                    ExternalPropertyIntakeErrors.Prefix(prefix, "Property not found"),
                    "Property not found",
                    attempt);
            }

            if (!isExactMatch || existingProperty == null)
            {
                return new ExternalPropertyPatchResult(
                    false,
                    keys.PropertyCode,
                    null,
                    ExternalPropertyIntakeErrors.Prefix(prefix, "Property not found"),
                    "Property not found",
                    attempt);
            }

            var (merged, updateDto, mergeError) = ExternalPropertyPatchMerger.TryMerge(existingProperty, propertyBody, keys);
            if (!merged || updateDto == null)
            {
                var prefixedMerge = ExternalPropertyIntakeErrors.Prefix(prefix, mergeError);
                return new ExternalPropertyPatchResult(false, keys.PropertyCode, null, prefixedMerge, prefixedMerge, attempt);
            }

            var (contactsApplied, contactPatchError) = await TryApplyExternalContactPatchesAsync(propertyBody, context, updateDto, SystemUserId);
            if (!contactsApplied)
            {
                var prefixedContact = ExternalPropertyIntakeErrors.Prefix(prefix, contactPatchError);
                return new ExternalPropertyPatchResult(false, keys.PropertyCode, null, prefixedContact, prefixedContact, attempt);
            }

            var vendorContactInRequest = ExternalPropertyIntakeJson.TryGetContact(propertyBody, "vendor", out _);
            var (leaseContactsValid, leaseContactsError) = CreateExternalPropertyDto.ValidateLeaseTypeContacts(
                updateDto.PropertyLeaseTypeId,
                updateDto.Owner1Id,
                updateDto.VendorId,
                vendorContactInRequest);
            if (!leaseContactsValid)
            {
                var prefixedLease = ExternalPropertyIntakeErrors.Prefix(prefix, leaseContactsError);
                return new ExternalPropertyPatchResult(false, keys.PropertyCode, null, prefixedLease, prefixedLease, attempt);
            }

            if ((PropertyLeaseType)updateDto.PropertyLeaseTypeId == PropertyLeaseType.PropertyManagement)
                updateDto.VendorId = null;

            var (updateResult, updateError) = await TryUpdateExternalPropertyAsync(existingProperty, updateDto);
            if (updateResult == null)
            {
                var prefixedUpdate = ExternalPropertyIntakeErrors.Prefix(prefix, updateError);
                return new ExternalPropertyPatchResult(false, keys.PropertyCode, null, prefixedUpdate, prefixedUpdate, attempt);
            }

            var agreementError = await SaveExternalPropertyAgreementAsync(updateResult, agreementValues);
            if (agreementError != null)
            {
                var prefixedAgreement = ExternalPropertyIntakeErrors.Prefix(prefix, agreementError);
                return new ExternalPropertyPatchResult(false, keys.PropertyCode, null, prefixedAgreement, prefixedAgreement, attempt);
            }

            var patchedOwnerIds = new List<Guid?>();
            if (ExternalPropertyIntakeJson.TryGetContact(propertyBody, "owner1", out _))
                patchedOwnerIds.Add(updateDto.Owner1Id);
            if (ExternalPropertyIntakeJson.TryGetContact(propertyBody, "owner2", out _))
                patchedOwnerIds.Add(updateDto.Owner2Id);
            if (ExternalPropertyIntakeJson.TryGetContact(propertyBody, "owner3", out _))
                patchedOwnerIds.Add(updateDto.Owner3Id);
            await _contactManager.LinkPropertyToOwnersAsync(updateResult.PropertyCode, context.OrganizationId, SystemUserId, patchedOwnerIds);

            var updatedProperty = new PropertyResponseDto(updateResult);
            var detail = $"Property {updatedProperty.PropertyCode} updated.";
            if (agreementValues.HasAny)
                detail += " Agreement saved.";
            ExternalPropertyPhotoImportCreatedResponseDto? photoImport = null;
            string? photoImportError = null;

            if (photosFieldPresent && patchPhotos != null)
            {
                var (syncImport, syncError, syncDetail) = await SyncExternalPhotosAsync(keys, updateResult, patchPhotos);
                photoImport = syncImport;
                photoImportError = syncError;
                if (!string.IsNullOrWhiteSpace(syncDetail))
                    detail += $" {syncDetail}";

                if (syncError != null)
                {
                    return new ExternalPropertyPatchResult(
                        true,
                        updatedProperty.PropertyCode,
                        updatedProperty,
                        null,
                        detail,
                        attempt,
                        photoImport,
                        photoImportError);
                }
            }

            return new ExternalPropertyPatchResult(
                true,
                updatedProperty.PropertyCode,
                updatedProperty,
                null,
                detail,
                attempt,
                photoImport,
                photoImportError);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error updating external property intake request. OrganizationId={OrganizationId}, OfficeId={OfficeId}, PropertyCode={PropertyCode}, VendorId={VendorId}",
                context.OrganizationId,
                context.OfficeId,
                keys.PropertyCode,
                context.PartnerVendorId);
            return new ExternalPropertyPatchResult(
                false,
                keys.PropertyCode,
                null,
                "An error occurred while saving the property",
                ex.Message,
                attempt);
        }
    }

    private async Task<(Property? Property, bool IsExactMatch, IActionResult? ErrorResult)> ResolveExternalPropertyByKeysAsync(ExternalPropertyKeyDto keys)
    {
        var property = await _propertyRepository.GetPropertyByCodeIncludingDeletedAsync(
            keys.PropertyCode,
            keys.OrganizationId,
            keys.OfficeId);
        if (property == null)
            return (null, false, null);

        return (property, true, null);
    }

    // The shared external API access check (organization, API key, and office / partner vendor when given).
    private async Task<IActionResult?> CheckExternalPropertyAccessAsync(Guid organizationId, int? officeId = null, Guid? partnerVendorId = null)
    {
        var status = await _externalAccessManager.CheckPropertyApiAccessAsync(organizationId, Request.Headers["X-Api-Key"].FirstOrDefault(), officeId, partnerVendorId);
        var accessError = ToExternalAccessError(status);
        if (accessError != null)
            return accessError;

        SetApplicationLogContext(organizationId, officeId);
        return null;
    }

    private static ExternalPropertyApiAttemptLog BuildExternalPropertyAttempt(
        CreateExternalPropertyDto dto,
        ExternalPropertyIntakeContext context,
        string eventType,
        string operation)
    {
        return new ExternalPropertyApiAttemptLog
        {
            OrganizationId = context.OrganizationId,
            OfficeId = context.OfficeId,
            VendorId = context.PartnerVendorId,
            PropertyCode = dto.PropertyCode?.Trim(),
            EventType = eventType,
            Operation = operation
        };
    }

    private sealed record ExternalPropertyUpsertResult(
        bool Success,
        bool Updated,
        int StatusCode,
        PropertyResponseDto? Property,
        string? ErrorMessage,
        string? Detail,
        ExternalPropertyApiAttemptLog Attempt,
        ExternalPropertyPhotoImportCreatedResponseDto? PhotoImport = null,
        string? PhotoImportError = null);

    private async Task<ExternalPropertyUpsertResult> UpsertExternalPropertyAsync(
        CreateExternalPropertyDto dto,
        ExternalPropertyIntakeContext context,
        string operation)
    {
        var propertyCode = (dto.PropertyCode ?? string.Empty).Trim();
        var attempt = BuildExternalPropertyAttempt(dto, context, PropertyUploadLogEvents.PropertyCreate, operation);
        var keys = new ExternalPropertyKeyDto
        {
            OrganizationId = context.OrganizationId,
            OfficeId = context.OfficeId,
            VendorId = context.PartnerVendorId,
            PropertyCode = propertyCode
        };

        try
        {
            var (contactsResolved, owner1Id, owner2Id, owner3Id, propertyVendorContactId, contactError) = await ResolveExternalPropertyContactsAsync(dto, context, SystemUserId);
            if (!contactsResolved)
            {
                return new ExternalPropertyUpsertResult(
                    false,
                    false,
                    StatusCodes.Status400BadRequest,
                    null,
                    contactError ?? "Invalid request data",
                    contactError,
                    attempt);
            }

            var (existingProperty, isExactMatch, resolveError) = await ResolveExternalPropertyByKeysAsync(keys);
            if (resolveError != null)
            {
                return new ExternalPropertyUpsertResult(
                    false,
                    false,
                    StatusCodes.Status404NotFound,
                    null,
                    "Property not found",
                    "Property not found",
                    attempt);
            }

            if (isExactMatch && existingProperty != null)
            {
                attempt = BuildExternalPropertyAttempt(dto, context, PropertyUploadLogEvents.PropertyUpdate, operation);
                var updateDto = dto.ToUpdatePropertyDto(existingProperty, propertyCode, context, owner1Id, owner2Id, owner3Id, propertyVendorContactId);
                var (updateResult, updateError) = await TryUpdateExternalPropertyAsync(existingProperty, updateDto);
                if (updateResult == null)
                {
                    return new ExternalPropertyUpsertResult(
                        false,
                        true,
                        StatusCodes.Status400BadRequest,
                        null,
                        updateError ?? "Invalid request data",
                        updateError,
                        attempt);
                }

                var updatedAgreementError = await SaveExternalPropertyAgreementAsync(updateResult, dto.ToAgreementValues());
                if (updatedAgreementError != null)
                {
                    return new ExternalPropertyUpsertResult(
                        false,
                        true,
                        StatusCodes.Status400BadRequest,
                        null,
                        updatedAgreementError,
                        updatedAgreementError,
                        attempt);
                }

                var updatedProperty = new PropertyResponseDto(updateResult);
                await _contactManager.LinkPropertyToOwnersAsync(updatedProperty.PropertyCode, context.OrganizationId, SystemUserId, [owner1Id, owner2Id, owner3Id]);
                var (updatedPhotoImport, updatedPhotoImportError, updatedPhotoSyncDetail) = await SyncPropertyPhotosIfProvidedAsync(dto, keys, updateResult);
                var updatedDetail = BuildUpsertDetail(updatedProperty.PropertyCode, true, updatedPhotoSyncDetail, updatedPhotoImportError, dto.ToAgreementValues().HasAny);
                return new ExternalPropertyUpsertResult(
                    true,
                    true,
                    StatusCodes.Status200OK,
                    updatedProperty,
                    null,
                    updatedDetail,
                    attempt,
                    updatedPhotoImport,
                    updatedPhotoImportError);
            }

            var createDto = dto.ToCreatePropertyDto(propertyCode, context, owner1Id, owner2Id, owner3Id, propertyVendorContactId);
            if (dto.MonthlyUtilityAllowance == null)
            {
                var defaultUtilityAllowance = await _propertyManager.GetDefaultMonthlyUtilityAllowanceAsync(createDto.OrganizationId, createDto.OfficeId, (PropertyType)createDto.PropertyTypeId, createDto.Bedrooms);
                if (defaultUtilityAllowance.HasValue)
                    createDto.MonthlyUtilityAllowance = defaultUtilityAllowance.Value;
            }
            var (createIsValid, createErrorMessage) = createDto.IsValid();
            if (!createIsValid)
            {
                return new ExternalPropertyUpsertResult(
                    false,
                    false,
                    StatusCodes.Status400BadRequest,
                    null,
                    createErrorMessage ?? "Invalid request data",
                    createErrorMessage,
                    attempt);
            }

            var createdProperty = await _propertyRepository.CreateAsync(createDto.ToModel(SystemUserId));
            var createdAgreementError = await SaveExternalPropertyAgreementAsync(createdProperty, dto.ToAgreementValues());
            if (createdAgreementError != null)
            {
                return new ExternalPropertyUpsertResult(
                    false,
                    false,
                    StatusCodes.Status400BadRequest,
                    null,
                    createdAgreementError,
                    createdAgreementError,
                    attempt);
            }

            var createdResponse = new PropertyResponseDto(createdProperty);
            await _contactManager.LinkPropertyToOwnersAsync(createdResponse.PropertyCode, context.OrganizationId, SystemUserId, [owner1Id, owner2Id, owner3Id]);
            var (createdPhotoImport, createdPhotoImportError, createdPhotoSyncDetail) = await SyncPropertyPhotosIfProvidedAsync(dto, keys, createdProperty);
            var createdDetail = BuildUpsertDetail(createdResponse.PropertyCode, false, createdPhotoSyncDetail, createdPhotoImportError, dto.ToAgreementValues().HasAny);
            return new ExternalPropertyUpsertResult(
                true,
                false,
                StatusCodes.Status200OK,
                createdResponse,
                null,
                createdDetail,
                attempt,
                createdPhotoImport,
                createdPhotoImportError);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error upserting external property intake request. OrganizationId={OrganizationId}, OfficeId={OfficeId}, PropertyCode={PropertyCode}, VendorId={VendorId}",
                context.OrganizationId,
                context.OfficeId,
                dto.PropertyCode,
                context.PartnerVendorId);

            var errorMessage = ExternalPropertyIntakeErrors.TranslateSaveError(GetExternalPropertySaveErrorMessage(ex));
            var isClientError = errorMessage.Contains("stored procedure", StringComparison.OrdinalIgnoreCase)
                || errorMessage.Contains("Violation of UNIQUE KEY", StringComparison.OrdinalIgnoreCase)
                || errorMessage.Contains("Cannot insert the value NULL", StringComparison.OrdinalIgnoreCase);

            return new ExternalPropertyUpsertResult(
                false,
                false,
                isClientError ? StatusCodes.Status400BadRequest : StatusCodes.Status500InternalServerError,
                null,
                errorMessage,
                ex.Message,
                attempt);
        }
    }

    private static string GetExternalPropertySaveErrorMessage(Exception ex)
    {
        var message = ex.InnerException?.Message ?? ex.Message;
        if (string.IsNullOrWhiteSpace(message))
            return "An error occurred while saving the property";

        return message.Length > 500 ? message[..500] : message;
    }

    private async Task<(ExternalPropertyPhotoImportCreatedResponseDto? PhotoImport, string? PhotoImportError, string? PhotoSyncDetail)> SyncPropertyPhotosIfProvidedAsync(
        CreateExternalPropertyDto dto,
        ExternalPropertyKeyDto keys,
        Property property)
    {
        if (dto.Photos == null)
            return (null, null, null);

        var (photoImport, syncError, syncDetail) = await SyncExternalPhotosAsync(keys, property, dto.Photos);
        return (photoImport, syncError, syncDetail);
    }

    private static string BuildUpsertDetail(
        string propertyCode,
        bool updated,
        string? photoSyncDetail,
        string? photoImportError,
        bool agreementSaved = false)
    {
        var detail = updated
            ? $"Property {propertyCode} updated."
            : $"Property {propertyCode} created.";

        if (agreementSaved)
            detail += " Agreement saved.";

        if (!string.IsNullOrWhiteSpace(photoSyncDetail))
            detail += $" {photoSyncDetail}";

        if (!string.IsNullOrWhiteSpace(photoImportError))
            detail += $" Photo sync failed: {photoImportError}";

        return detail;
    }

    private async Task<(Property? Property, string? ErrorMessage)> TryUpdateExternalPropertyAsync(Property existingProperty, UpdatePropertyDto updateDto)
    {
        var (updateIsValid, updateErrorMessage) = updateDto.IsValid();
        if (!updateIsValid)
            return (null, updateErrorMessage ?? "Invalid request data");

        updateDto.IsDeleted = false;

        var updatedProperty = await _propertyManager.UpdatePropertyAsync(updateDto.ToModel(SystemUserId), existingProperty, SystemUserId);
        return (updatedProperty, null);
    }

    private async Task<string?> SaveExternalPropertyAgreementAsync(Property property, ExternalPropertyAgreementValues values)
    {
        try
        {
            return await _propertyManager.SaveExternalPropertyAgreementAsync(property, values);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving external property agreement. PropertyId={PropertyId}, PropertyCode={PropertyCode}", property.PropertyId, property.PropertyCode);
            return ExternalPropertyIntakeErrors.TranslateSaveError(ex.InnerException?.Message ?? ex.Message);
        }
    }

    // Photos sent with a property: PropertyManager removes, reorders and queues them; the response gets the queued import.
    private async Task<(ExternalPropertyPhotoImportCreatedResponseDto? PhotoImport, string? ErrorMessage, string? Detail)> SyncExternalPhotosAsync(ExternalPropertyKeyDto keys, Property property, IReadOnlyList<ExternalPropertyPhotoUrlItemDto> photos)
    {
        var photoKeys = new ExternalPhotoKeys { OrganizationId = keys.OrganizationId, OfficeId = keys.OfficeId, VendorId = keys.VendorId, PropertyCode = keys.PropertyCode };
        var desiredPhotos = photos.Select(photo => new ExternalPhoto { Url = photo.Url, SortOrder = photo.SortOrder }).ToList();
        var (queued, errorMessage, detail) = await _propertyManager.SyncExternalPhotosAsync(photoKeys, property, desiredPhotos);
        var photoImport = queued == null ? null : new ExternalPropertyPhotoImportCreatedResponseDto { ImportId = queued.ImportId, PropertyCode = queued.PropertyCode, Status = queued.Status, PhotoCount = queued.PhotoCount };
        return (photoImport, errorMessage, detail);
    }
}
