using System.Text.Json;

namespace RentAll.Api.Dtos.Properties.Properties;

public class CreateExternalPropertyRequestDto
{
    public const int MaxPropertiesPerRequest = 50;

    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public Guid VendorId { get; set; }
    public List<CreateExternalPropertyDto> Properties { get; set; } = [];

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        var errors = new List<string>();
        if (OrganizationId == Guid.Empty)
            errors.Add("OrganizationId is required");

        if (OfficeId <= 0)
            errors.Add("OfficeId is required");

        if (VendorId == Guid.Empty)
            errors.Add("VendorId is required");

        if (Properties == null || Properties.Count == 0)
            errors.Add("Properties must contain at least one item");
        else if (Properties.Count > MaxPropertiesPerRequest)
            errors.Add($"Properties cannot exceed {MaxPropertiesPerRequest} items per request");

        if (Properties != null)
        {
            for (var index = 0; index < Properties.Count; index++)
            {
                var (itemIsValid, itemError) = Properties[index].IsValid();
                if (!itemIsValid)
                    errors.Add($"Properties[{index}]: {itemError}");
            }
        }

        return errors.Count == 0 ? (true, null) : (false, ExternalPropertyIntakeErrors.Join(errors));
    }

    public ExternalPropertyIntakeContext ToIntakeContext()
    {
        return new ExternalPropertyIntakeContext
        {
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            PartnerVendorId = VendorId
        };
    }

    /// <summary>
    /// Request-level problems (organizationId, officeId, vendorId, the properties array, more than 50 items) fail the whole
    /// request. Each property is checked on its own: an invalid one comes back as that item's error and the rest still go through.
    /// </summary>
    public static (bool Success, ExternalPropertyIntakeContext? Context, List<ExternalPropertyIntakeItem>? Items, string? ErrorMessage) TryParseFromBody(JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object)
            return (false, null, null, "Property data is required");

        var errors = new List<string>();
        ExternalPropertyIntakeJson.CollectIntakeContextErrors(body, errors, out var context);

        var items = new List<ExternalPropertyIntakeItem>();
        var (propertiesParsed, propertiesElement, propertiesError) = ExternalPropertyIntakeJson.TryParseRequiredPropertiesArray(body);
        if (!propertiesParsed)
            errors.Add(propertiesError ?? "Properties must contain at least one item");
        else if (propertiesElement.GetArrayLength() > MaxPropertiesPerRequest)
            errors.Add($"Properties cannot exceed {MaxPropertiesPerRequest} items per request");
        else
        {
            var index = 0;
            foreach (var propertyElement in propertiesElement.EnumerateArray())
            {
                var prefix = $"Properties[{index}]";
                var propertyCode = propertyElement.ValueKind == JsonValueKind.Object
                    && ExternalPropertyIntakeJson.TryGetProperty(propertyElement, "propertyCode", out var codeElement)
                    && codeElement.ValueKind == JsonValueKind.String
                    ? (codeElement.GetString() ?? string.Empty).Trim()
                    : string.Empty;
                var itemErrors = ExternalPropertyIntakeErrors.CollectFromJson(propertyElement, prefix);
                CreateExternalPropertyDto? propertyDto = null;
                if (itemErrors.Count == 0)
                {
                    try
                    {
                        propertyDto = ExternalPropertyIntakeJson.DeserializePropertyItem(propertyElement);
                        var (itemIsValid, itemError) = propertyDto.IsValid();
                        if (!itemIsValid)
                        {
                            itemErrors.Add($"{prefix}: {itemError}");
                            propertyDto = null;
                        }
                    }
                    catch (JsonException ex)
                    {
                        itemErrors.Add(ExternalPropertyIntakeErrors.FromJsonException(ex, propertyElement, prefix));
                        propertyDto = null;
                    }
                }

                items.Add(new ExternalPropertyIntakeItem(index, propertyCode, propertyElement, propertyDto, itemErrors.Count > 0 ? ExternalPropertyIntakeErrors.Join(itemErrors) : null));
                index++;
            }
        }

        if (errors.Count > 0 || context == null)
            return (false, null, null, errors.Count > 0 ? ExternalPropertyIntakeErrors.Join(errors) : "Invalid request data");

        return (true, context, items, null);
    }
}

/// <summary>One property of a POST batch: the parsed property when it is valid, otherwise its validation error.</summary>
public sealed record ExternalPropertyIntakeItem(int Index, string PropertyCode, JsonElement Body, CreateExternalPropertyDto? Property, string? ErrorMessage);
