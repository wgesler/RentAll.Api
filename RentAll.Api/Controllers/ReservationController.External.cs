using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Services;
using RentAll.Domain.Constants;
using System.Text.Json;

namespace RentAll.Api.Controllers;

public partial class ReservationController
{
    [AllowAnonymous]
    [HttpPost("external")]
    public async Task<IActionResult> CreateExternalReservation([FromBody] JsonElement body)
    {
        var (parsed, context, reservations, parseError) = CreateExternalReservationRequestDto.TryParseFromBody(body);
        if (!parsed || context == null || reservations == null)
            return BadRequest(parseError ?? "Invalid request data");

        var organizationAccessError = await ValidateExternalReservationOrganizationAccessAsync(context.OrganizationId);
        if (organizationAccessError != null)
            return organizationAccessError;

        var accessError = await ValidateExternalReservationAccessAsync(context.OrganizationId, context.OfficeId);
        if (accessError != null)
            return accessError;

        var partnerError = await ValidateExternalReservationPartnerAsync(context.OrganizationId, context.PartnerVendorId);
        if (partnerError != null)
            return partnerError;

        var response = new ExternalReservationBatchResponseDto();
        foreach (var intakeItem in reservations)
        {
            var dto = intakeItem.Reservation;
            var item = new ExternalReservationBatchItemResultDto
            {
                Index = intakeItem.Index,
                PropertyCode = intakeItem.PropertyCode,
                ReferenceNo = intakeItem.ReferenceNo,
                ExternalRefNo = intakeItem.ExternalRefNo
            };

            // One bad reservation does not fail the batch: it comes back as a failed item.
            if (dto == null || intakeItem.ErrorMessage != null)
            {
                item.Success = false;
                item.ErrorMessage = intakeItem.ErrorMessage ?? "Invalid reservation data";
                await TryLogExternalReservationSaveFailureAsync(context, item, StatusCodes.Status400BadRequest);
                response.Results.Add(item);
                continue;
            }

            try
            {
                var (success, updated, reservation, errorMessage) = await UpsertExternalReservationAsync(dto, context);
                item.Success = success;
                item.Updated = updated;
                item.ErrorMessage = errorMessage;
                item.Reservation = reservation == null ? null : ExternalReservationExportItemDto.FromReservation(reservation);
                item.ReservationCode = reservation?.ReservationCode;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ExternalReservationTrace] Error upserting external reservation {PropertyCode} {ExternalRefNo}", item.PropertyCode, item.ExternalRefNo);
                item.Success = false;
                item.ErrorMessage = GetExternalReservationSaveErrorMessage(ex);
                await TryLogExternalReservationSaveFailureAsync(context, item, StatusCodes.Status500InternalServerError);
                response.Results.Add(item);
                continue;
            }

            if (item.Success)
                await TryLogExternalReservationSavedAsync(context, item);
            else
                await TryLogExternalReservationSaveFailureAsync(context, item, StatusCodes.Status400BadRequest);

            response.Results.Add(item);
        }

        response.SuccessCount = response.Results.Count(result => result.Success);
        response.FailureCount = response.Results.Count - response.SuccessCount;
        return Ok(response);
    }

    [AllowAnonymous]
    [HttpGet("external")]
    public async Task<IActionResult> GetExternalReservationsAsync([FromQuery] ExternalReservationExportQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        var accessError = await ValidateExternalReservationAccessAsync(query.OrganizationId, query.OfficeId);
        if (accessError != null)
            return accessError;

        try
        {
            var reservations = await _reservationRepository.GetExternalReservationsByOfficeAsync(query.OrganizationId, query.OfficeId);
            return Ok(ToExternalReservationListResponse(query, reservations));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting external reservations. OrganizationId={OrganizationId}, OfficeId={OfficeId}", query.OrganizationId, query.OfficeId);
            return ServerError("An error occurred while retrieving reservations");
        }
    }

    // .../code/{reservationCode}: lookup by RentAll's reservationCode.
    [AllowAnonymous]
    [HttpGet("code/{reservationCode}")]
    public async Task<IActionResult> GetExternalReservationByCodeAsync(string reservationCode, [FromQuery] ExternalReservationExportQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        if (string.IsNullOrWhiteSpace(reservationCode))
            return BadRequest("ReservationCode is required");

        var accessError = await ValidateExternalReservationAccessAsync(query.OrganizationId, query.OfficeId);
        if (accessError != null)
            return accessError;

        try
        {
            var lookup = reservationCode.Trim();
            var reservations = await _reservationRepository.GetExternalReservationsByOfficeAsync(query.OrganizationId, query.OfficeId);
            var matches = reservations.Where(reservation =>
                string.Equals(reservation.ReservationCode?.Trim(), lookup, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count == 0)
                return NotFound("Reservation not found");

            return Ok(ToExternalReservationListResponse(query, matches));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting external reservation by code. OrganizationId={OrganizationId}, OfficeId={OfficeId}, ReservationCode={ReservationCode}", query.OrganizationId, query.OfficeId, reservationCode);
            return ServerError("An error occurred while retrieving the reservation");
        }
    }

    // .../external/{externalRefNo}: lookup by the client's externalRefNo only.
    [AllowAnonymous]
    [HttpGet("external/{externalRefNo}")]
    public async Task<IActionResult> GetExternalReservationByRefNoAsync(string externalRefNo, [FromQuery] ExternalReservationExportQueryDto query)
    {
        if (query == null)
            return BadRequest("Query parameters are required");

        var (isValid, errorMessage) = query.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        if (string.IsNullOrWhiteSpace(externalRefNo))
            return BadRequest("ExternalRefNo is required");

        var accessError = await ValidateExternalReservationAccessAsync(query.OrganizationId, query.OfficeId);
        if (accessError != null)
            return accessError;

        try
        {
            var externalRef = externalRefNo.Trim();
            var reservations = await _reservationRepository.GetExternalReservationsByOfficeAsync(query.OrganizationId, query.OfficeId);
            var matches = reservations.Where(reservation =>
                string.Equals(reservation.ExternalRefNo?.Trim(), externalRef, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count == 0)
                return NotFound("Reservation not found");

            return Ok(ToExternalReservationListResponse(query, matches));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting external reservation. OrganizationId={OrganizationId}, OfficeId={OfficeId}, ExternalRefNo={ExternalRefNo}", query.OrganizationId, query.OfficeId, externalRefNo);
            return ServerError("An error occurred while retrieving the reservation");
        }
    }

    private static ExternalReservationListResponseDto ToExternalReservationListResponse(ExternalReservationExportQueryDto query, IEnumerable<Reservation> reservations)
    {
        return new ExternalReservationListResponseDto
        {
            OrganizationId = query.OrganizationId,
            OfficeId = query.OfficeId,
            Reservations = reservations.Select(ExternalReservationExportItemDto.FromReservation).ToList()
        };
    }

    private async Task<(bool Success, bool Updated, Reservation? Reservation, string? ErrorMessage)> UpsertExternalReservationAsync(CreateExternalReservationDto dto, ExternalPropertyIntakeContext context)
    {
        var property = await _propertyRepository.GetPropertyByCodeAsync(dto.PropertyCode.Trim(), context.OrganizationId);
        if (property == null)
            return (false, false, null, $"Property '{dto.PropertyCode.Trim()}' was not found.");

        var existing = await _reservationRepository.GetReservationByPropertyCodeAndExternalRefNoAsync(
            context.OrganizationId, property.PropertyCode, dto.ExternalRefNo.Trim());

        var stayError = await ValidateExternalReservationStayAsync(property, dto.ArrivalDate, dto.DepartureDate, existing?.ReservationId);
        if (stayError != null)
            return (false, false, null, stayError);

        var contactIds = new List<Guid>();
        var contactEntityType = dto.ExpectedContactEntityType;
        var (contactOk, contactId, contactError) = await ResolveExternalContactAsync(dto.Contact!, contactEntityType, "contact", context, SystemUserId);
        if (!contactOk || contactId == null || contactId == Guid.Empty)
            return (false, false, null, contactError ?? "contact is required.");
        contactIds.Add(contactId.Value);

        Guid? companyId = null;
        if (dto.Company != null)
        {
            var (companyOk, resolvedCompanyId, companyError) = await ResolveExternalContactAsync(dto.Company, EntityType.Company, "companyContact", context, SystemUserId);
            if (!companyOk)
                return (false, false, null, companyError);
            companyId = resolvedCompanyId;
        }

        var (agentOk, agentId, agentError) = await ResolveExternalAgentAsync(dto, context);
        if (!agentOk)
            return (false, false, null, agentError);

        if (existing != null)
        {
            dto.ApplyToExisting(existing, property, contactIds, companyId, agentId);
            existing.ModifiedBy = SystemUserId;
            var updated = await _reservationRepository.UpdateByIdAsync(existing);
            return (true, true, updated, null);
        }

        var createDto = dto.ToCreateReservationDto(context.OrganizationId, property.OfficeId, property.PropertyId, property, contactIds, companyId, agentId);
        createDto.ExtraFeeLines = [];
        var (isValid, validationError) = createDto.IsValid(property.PropertyLeaseType);
        if (!isValid)
            return (false, false, null, validationError);

        var code = await _organizationManager.GenerateEntityCodeAsync(context.OrganizationId, EntityType.Reservation);
        var model = createDto.ToModel(code, SystemUserId);
        model.ExternalRefNo = dto.ExternalRefNo.Trim();
        model.ExtraFeeLines = dto.ToExtraFeeLines();
        var created = await _reservationRepository.CreateAsync(model);
        return (true, false, created, null);
    }

    private async Task<string?> ValidateExternalReservationStayAsync(Property property, DateOnly arrival, DateOnly departure, Guid? excludeReservationId)
    {
        if (property.AvailableFrom.HasValue && arrival < property.AvailableFrom.Value)
            return $"This property is not available until {property.AvailableFrom.Value:M'/'d'/'yyyy}.";

        if (property.AvailableUntil.HasValue && departure > property.AvailableUntil.Value)
            return $"This property is not available after {property.AvailableUntil.Value:M'/'d'/'yyyy}.";

        var reservations = await _reservationRepository.GetReservationListByPropertyIdAsync(property.PropertyId, property.OrganizationId);
        var conflict = reservations.FirstOrDefault(reservation => reservation.ReservationId != excludeReservationId && arrival < reservation.DepartureDate && departure > reservation.ArrivalDate);
        if (conflict == null)
            return null;

        var reservationCode = string.IsNullOrWhiteSpace(conflict.ReservationCode) ? conflict.ReservationId.ToString() : conflict.ReservationCode;
        return $"The selected dates overlap with an existing reservation {reservationCode}.";
    }

    private async Task<(bool Success, Guid? ContactId, string? ErrorMessage)> ResolveExternalContactAsync(
        ExternalPropertyContactDto contact, EntityType entityType, string fieldLabel, ExternalPropertyIntakeContext context, Guid currentUser)
    {
        if (contact.EntityTypeId == 0)
            contact.EntityTypeId = (int)entityType;

        var (isValid, validationError) = contact.IsValid(fieldLabel);
        if (!isValid)
            return (false, null, validationError);

        var (existing, lookupError) = await _externalPropertyOwnerContactResolver.FindExistingExternalContactAsync(contact, entityType, context.OrganizationId, context.OfficeId, fieldLabel);
        if (lookupError != null)
            return (false, null, lookupError);

        if (existing != null)
        {
            contact.ApplyToExistingOwnerContact(existing, context.OfficeId, currentUser);
            var updated = await _contactRepository.UpdateByIdAsync(existing);
            await _contactManager.ApplyExternalContactBankAsync(updated, contact.BankName, contact.RoutingNumber, contact.AccountNumber, contact.BankAccountTypeId, contact.NameOnAccount, currentUser);
            return (true, updated.ContactId, null);
        }

        var code = await _contactManager.GenerateContactCodeAsync(context.OrganizationId, (int)entityType);
        var created = entityType switch
        {
            EntityType.Company => await _contactRepository.CreateAsync(contact.ToNewCompanyContactModel(context.OrganizationId, context.OfficeId, code, currentUser)),
            EntityType.Owner => await _contactRepository.CreateAsync(contact.ToNewOwnerContactModel(context.OrganizationId, context.OfficeId, code, currentUser)),
            _ => await _contactRepository.CreateAsync(contact.ToNewTenantContactModel(context.OrganizationId, context.OfficeId, code, currentUser))
        };
        await _contactManager.ApplyExternalContactBankAsync(created, contact.BankName, contact.RoutingNumber, contact.AccountNumber, contact.BankAccountTypeId, contact.NameOnAccount, currentUser);
        return (true, created.ContactId, null);
    }

    private async Task<(bool Success, Guid? AgentId, string? ErrorMessage)> ResolveExternalAgentAsync(CreateExternalReservationDto dto, ExternalPropertyIntakeContext context)
    {
        if (dto.ReservationTypeId == (int)ReservationType.Owner)
            return (true, null, null);

        if (!string.IsNullOrWhiteSpace(dto.AgentCode))
        {
            var agent = await _organizationRepository.GetAgentByCodeAsync(dto.AgentCode.Trim(), context.OrganizationId);
            return agent == null ? (false, null, $"agentCode '{dto.AgentCode.Trim()}' was not found.") : (true, agent.AgentId, null);
        }

        return (false, null, "agentCode is required.");
    }

    private async Task<IActionResult?> ValidateExternalReservationOrganizationAccessAsync(Guid organizationId)
    {
        var organization = await _organizationRepository.GetOrganizationByIdAsync(organizationId);
        if (organization == null)
            return BadRequest("Invalid OrganizationId");

        if (!await _externalApiKeyService.IsApiKeyValidAsync(Request.Headers["X-Api-Key"].FirstOrDefault(), organization.GetExternalPropertyKeyVaultSecretName()))
            return Unauthorized("Invalid API key");

        SetApplicationLogContext(organizationId, null);
        return null;
    }

    private async Task<IActionResult?> ValidateExternalReservationAccessAsync(Guid organizationId, int officeId)
    {
        var organizationError = await ValidateExternalReservationOrganizationAccessAsync(organizationId);
        if (organizationError != null)
            return organizationError;

        var office = await _organizationRepository.GetOfficeByIdAsync(officeId, organizationId);
        if (office == null)
            return BadRequest("Invalid OfficeId for OrganizationId");

        SetApplicationLogContext(organizationId, officeId);
        return null;
    }

    private async Task<IActionResult?> ValidateExternalReservationPartnerAsync(Guid organizationId, Guid partnerVendorId)
    {
        if (partnerVendorId == Guid.Empty)
            return BadRequest("VendorId is required");

        var partner = await _contactRepository.GetContactByIdsAsync(partnerVendorId, organizationId);
        if (partner == null || partner.EntityType != EntityType.Vendor)
            return BadRequest("Invalid VendorId");

        return null;
    }

    /// <summary>One Property Uploads row per reservation a partner creates or updates, so every external save is visible by vendor.</summary>
    private async Task TryLogExternalReservationSavedAsync(ExternalPropertyIntakeContext context, ExternalReservationBatchItemResultDto item)
    {
        var detail = $"{(item.Updated ? "Updated" : "Created")} reservation {item.ReservationCode} ExternalRefNo={item.ExternalRefNo}.";
        try
        {
            await _propertyUploadLogManager.LogExternalApiAttemptAsync(new ExternalPropertyApiAttemptLog
            {
                OrganizationId = context.OrganizationId,
                OfficeId = context.OfficeId,
                VendorId = context.PartnerVendorId,
                PropertyCode = item.PropertyCode,
                EventType = item.Updated ? PropertyUploadLogEvents.ReservationUpdate : PropertyUploadLogEvents.ReservationCreate,
                Operation = PropertyUploadLogOperations.CreateReservation,
                Detail = detail
            }, StatusCodes.Status200OK, detail);
        }
        catch (Exception logEx)
        {
            _logger.LogError(logEx, "[ExternalReservationTrace] Property Uploads log failed PropertyCode={PropertyCode} ExternalRefNo={ExternalRefNo}", item.PropertyCode, item.ExternalRefNo);
        }
    }

    private async Task TryLogExternalReservationSaveFailureAsync(ExternalPropertyIntakeContext context, ExternalReservationBatchItemResultDto item, int httpStatusCode)
    {
        var errorMessage = string.IsNullOrWhiteSpace(item.ErrorMessage) ? "Reservation save failed" : item.ErrorMessage;
        var detail = string.IsNullOrWhiteSpace(item.ExternalRefNo)
            ? errorMessage
            : $"{errorMessage} ExternalRefNo={item.ExternalRefNo}.";
        try
        {
            await _propertyUploadLogManager.LogExternalSaveFailureAsync(
                context.OrganizationId,
                context.OfficeId,
                context.PartnerVendorId,
                item.PropertyCode,
                PropertyUploadLogEvents.ReservationCreate,
                PropertyUploadLogOperations.CreateReservation,
                detail,
                httpStatusCode);
        }
        catch (Exception logEx)
        {
            _logger.LogError(logEx, "[ExternalReservationTrace] Property Uploads log failed PropertyCode={PropertyCode} ExternalRefNo={ExternalRefNo}", item.PropertyCode, item.ExternalRefNo);
            item.ErrorMessage = $"{errorMessage} | Property Uploads log failed: {logEx.Message}";
        }
    }

    private static string GetExternalReservationSaveErrorMessage(Exception ex)
    {
        var parts = new List<string>();
        CollectExceptionMessages(ex, parts);
        var message = string.Join(" | ", parts.Distinct(StringComparer.OrdinalIgnoreCase));
        if (string.IsNullOrWhiteSpace(message))
            return ex.GetType().Name;

        return message.Length > 1500 ? message[..1500] : message;
    }

    private static void CollectExceptionMessages(Exception ex, List<string> parts)
    {
        if (ex is AggregateException aggregate)
        {
            foreach (var inner in aggregate.InnerExceptions)
                CollectExceptionMessages(inner, parts);
            return;
        }

        if (!string.IsNullOrWhiteSpace(ex.Message))
            parts.Add(ex.Message);

        if (ex.InnerException != null)
            CollectExceptionMessages(ex.InnerException, parts);
    }
}
