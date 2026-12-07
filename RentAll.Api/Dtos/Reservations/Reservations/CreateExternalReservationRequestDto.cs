using RentAll.Api.Dtos.External;
using System.Text.Json;

namespace RentAll.Api.Dtos.Reservations.Reservations;

public class CreateExternalReservationRequestDto
{
    public const int MaxReservationsPerRequest = 50;

    // Request-level problems fail the request; a bad reservation becomes a failed item and the rest still load.
    public static (bool Success, ExternalPropertyIntakeContext? Context, List<ExternalReservationIntakeItem>? Reservations, string? ErrorMessage) TryParseFromBody(JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object)
            return (false, null, null, "Reservation data is required");

        var errors = new List<string>();
        ExternalPropertyIntakeJson.CollectIntakeContextErrors(body, errors, out var context);

        var reservations = new List<ExternalReservationIntakeItem>();
        if (!ExternalPropertyIntakeJson.TryGetProperty(body, "reservations", out var reservationsElement))
            errors.Add("Reservations must contain at least one item");
        else if (reservationsElement.ValueKind != JsonValueKind.Array)
            errors.Add(reservationsElement.ValueKind == JsonValueKind.Object
                ? "Reservations must be a JSON array. Received a single object; wrap the reservation in an array."
                : $"Reservations must be a JSON array. Received {ExternalIntakeErrors.Describe(reservationsElement)}.");
        else if (reservationsElement.GetArrayLength() == 0)
            errors.Add("Reservations must contain at least one item");
        else if (reservationsElement.GetArrayLength() > MaxReservationsPerRequest)
            errors.Add($"Reservations cannot exceed {MaxReservationsPerRequest} items per request");
        else
        {
            var index = 0;
            foreach (var reservationElement in reservationsElement.EnumerateArray())
            {
                reservations.Add(ParseItem(reservationElement, index));
                index++;
            }
        }

        if (errors.Count > 0 || context == null)
            return (false, null, null, errors.Count > 0 ? ExternalIntakeErrors.Join(errors) : "Invalid request data");

        return (true, context, reservations, null);
    }

    private static ExternalReservationIntakeItem ParseItem(JsonElement reservationElement, int index)
    {
        var prefix = $"Reservations[{index}]";
        var propertyCode = ReadString(reservationElement, "propertyCode") ?? string.Empty;
        var externalRefNo = ReadString(reservationElement, "externalRefNo");
        var referenceNo = ReadString(reservationElement, "referenceNo");
        var itemErrors = CreateExternalReservationDto.CollectFromJson(reservationElement, prefix);
        CreateExternalReservationDto? reservationDto = null;
        try
        {
            reservationDto = ExternalIntakeErrors.Deserialize<CreateExternalReservationDto>(reservationElement);
            if (reservationDto == null)
                itemErrors.Add($"{prefix}: Reservation data is required");
            else
            {
                foreach (var error in reservationDto.CollectErrors())
                    itemErrors.Add(error.StartsWith(prefix, StringComparison.Ordinal) ? error : $"{prefix}.{error}");
            }
        }
        catch (JsonException ex)
        {
            itemErrors.Add($"{prefix}: {ExternalIntakeErrors.FromJsonException(ex, reservationElement)}");
        }

        var errorMessage = itemErrors.Count > 0 ? ExternalIntakeErrors.Join(itemErrors.Distinct().ToList()) : null;
        return new ExternalReservationIntakeItem(index, propertyCode, externalRefNo, referenceNo, errorMessage == null ? reservationDto : null, errorMessage);
    }

    private static string? ReadString(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object || !ExternalPropertyIntakeJson.TryGetProperty(element, name, out var value) || value.ValueKind != JsonValueKind.String)
            return null;

        var text = value.GetString()?.Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
}

public sealed record ExternalReservationIntakeItem(int Index, string PropertyCode, string? ExternalRefNo, string? ReferenceNo, CreateExternalReservationDto? Reservation, string? ErrorMessage);
