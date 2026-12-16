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

        var accessError = await CheckExternalReservationAccessAsync(context.OrganizationId, context.OfficeId, context.PartnerVendorId);
        if (accessError != null)
            return accessError;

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

        var accessError = await CheckExternalReservationAccessAsync(query.OrganizationId, query.OfficeId);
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

        var accessError = await CheckExternalReservationAccessAsync(query.OrganizationId, query.OfficeId);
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

        var accessError = await CheckExternalReservationAccessAsync(query.OrganizationId, query.OfficeId);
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
        var (property, existing, targetError) = await _reservationManager.GetExternalReservationTargetAsync(context.OrganizationId, dto.PropertyCode, dto.ExternalRefNo, dto.ArrivalDate, dto.DepartureDate);
        if (property == null)
            return (false, false, null, targetError);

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

        var (agentOk, agentId, agentError) = await _reservationManager.ResolveExternalAgentAsync(context.OrganizationId, dto.ReservationTypeId, dto.AgentCode);
        if (!agentOk)
            return (false, false, null, agentError);

        if (existing != null)
        {
            var oldArrival = existing.ArrivalDate;
            var oldDeparture = existing.DepartureDate;
            dto.ApplyToExisting(existing, property, contactIds, companyId, agentId);
            existing.ModifiedBy = SystemUserId;
            var updated = await _reservationRepository.UpdateByIdAsync(existing);
            await TrySendReservationChangeNotificationAsync(updated, false, updated.ArrivalDate != oldArrival, updated.DepartureDate != oldDeparture);
            return (true, true, updated, null);
        }

        var createDto = dto.ToCreateReservationDto(context.OrganizationId, property.OfficeId, property.PropertyId, property, contactIds, companyId, agentId);
        createDto.ExtraFeeLines = [];
        var (isValid, validationError) = createDto.IsValid(property.PropertyLeaseType);
        if (!isValid)
            return (false, false, null, validationError);

        // The manager gives it its reservation code.
        var model = createDto.ToModel(string.Empty, SystemUserId);
        model.ExternalRefNo = dto.ExternalRefNo.Trim();
        model.ExtraFeeLines = dto.ToExtraFeeLines();
        var created = await _reservationManager.CreateExternalReservationAsync(model);
        await TrySendReservationChangeNotificationAsync(created, true, false, false);
        return (true, false, created, null);
    }

    /// <summary>Emails the office's Email List for Reservations like the Reservation screen does. A failed email never fails the save.</summary>
    private async Task TrySendReservationChangeNotificationAsync(Reservation? reservation, bool isNewReservation, bool arrivalDateChanged, bool departureDateChanged)
    {
        if (reservation == null)
            return;
        try
        {
            await _emailManager.SendReservationChangeNotificationAsync(reservation, isNewReservation, arrivalDateChanged, departureDateChanged);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[ExternalReservationTrace] Reservation change email failed ReservationId={ReservationId}", reservation.ReservationId);
        }
    }

    private async Task<(bool Success, Guid? ContactId, string? ErrorMessage)> ResolveExternalContactAsync(
        ExternalPropertyContactDto contact, EntityType entityType, string fieldLabel, ExternalPropertyIntakeContext context, Guid currentUser)
    {
        if (contact.EntityTypeId == 0)
            contact.EntityTypeId = (int)entityType;

        var (isValid, validationError) = contact.IsValid(fieldLabel);
        if (!isValid)
            return (false, null, validationError);

        return await _contactManager.UpsertExternalReservationContactAsync(contact.ToModel(), entityType, fieldLabel, context.OrganizationId, context.OfficeId, currentUser);
    }

    private async Task<IActionResult?> CheckExternalReservationAccessAsync(Guid organizationId, int officeId, Guid? partnerVendorId = null)
    {
        var status = await _externalAccessManager.CheckPropertyApiAccessAsync(organizationId, Request.Headers["X-Api-Key"].FirstOrDefault(), officeId, partnerVendorId);
        var accessError = ToExternalAccessError(status);
        if (accessError != null)
            return accessError;

        SetApplicationLogContext(organizationId, officeId);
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
