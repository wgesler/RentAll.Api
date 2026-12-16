using RentAll.Domain.Helpers;
using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Organizations.ClientRequests;

/// <summary>The public Get Started form on the RentAll home page.</summary>
public class ClientRequestCreateDto
{
    private const int MaxLogoBytes = 2_000_000;
    private const int MaxCount = 100_000;

    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public int OrganizationTypeId { get; set; } = (int)OrganizationType.PropertyManagement;
    public string Address1 { get; set; } = string.Empty;
    public string? Address2 { get; set; }
    public string? Suite { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public bool IsInternational { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Fax { get; set; }
    public string ContactFirstName { get; set; } = string.Empty;
    public string ContactLastName { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public string? ContactPhone { get; set; }
    public string? Website { get; set; }
    public int PropertyCount { get; set; }
    public int OfficeCount { get; set; } = 1;
    public List<int> FeatureTypeIds { get; set; } = new();
    public FileDetails? Logo { get; set; }

    /// <summary>Hidden field people never see; bots that fill it in are ignored.</summary>
    public string? HomePage { get; set; }

    public bool IsBot => !string.IsNullOrWhiteSpace(HomePage);

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (!IsRequired(Name, 250))
            return (false, "Organization name is required (250 characters or less)");
        if (!IsOptional(DisplayName, 25))
            return (false, "Display name must be 25 characters or less");
        if (!Enum.IsDefined(typeof(OrganizationType), OrganizationTypeId) || OrganizationTypeId == (int)OrganizationType.Unknown)
            return (false, $"Invalid OrganizationTypeId value: {OrganizationTypeId}");
        if (!IsRequired(Address1, 100))
            return (false, "Address 1 is required (100 characters or less)");
        if (!IsOptional(Address2, 100))
            return (false, "Address 2 must be 100 characters or less");
        if (!IsOptional(Suite, 10))
            return (false, "Suite must be 10 characters or less");

        if (!IsInternational)
        {
            if (!IsRequired(City, 100))
                return (false, "City is required (100 characters or less)");
            if (string.IsNullOrWhiteSpace(State) || !UsStateCode.IsRecognized(State))
                return (false, "State must be a 2-letter US code or full state name");
            if (!IsRequired(Zip, 10))
                return (false, "Zip is required (10 characters or less)");
        }

        if (!IsRequired(Phone, 25))
            return (false, "Phone is required (25 characters or less)");
        if (!IsOptional(Fax, 25))
            return (false, "Fax must be 25 characters or less");
        if (!IsRequired(ContactFirstName, 100))
            return (false, "Contact first name is required (100 characters or less)");
        if (!IsRequired(ContactLastName, 100))
            return (false, "Contact last name is required (100 characters or less)");
        if (!IsRequired(ContactEmail, 250))
            return (false, "Contact email is required (250 characters or less)");
        if (!IsOptional(ContactPhone, 25))
            return (false, "Contact phone must be 25 characters or less");
        if (!IsOptional(Website, 250))
            return (false, "Website must be 250 characters or less");
        if (PropertyCount < 0 || PropertyCount > MaxCount)
            return (false, "Number of properties must be between 0 and 100,000");
        if (OfficeCount < 1 || OfficeCount > MaxCount)
            return (false, "Number of offices must be between 1 and 100,000");

        foreach (var featureTypeId in FeatureTypeIds ?? [])
        {
            if (!Enum.IsDefined(typeof(FeatureType), featureTypeId))
                return (false, $"Invalid FeatureTypeId value: {featureTypeId}");
        }

        if (Logo != null && !string.IsNullOrWhiteSpace(Logo.File))
        {
            if (!(Logo.ContentType ?? string.Empty).StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                return (false, "The logo must be an image");
            if (Logo.File.Length / 4 * 3 > MaxLogoBytes)
                return (false, "The logo must be 2 MB or smaller");
        }

        return (true, null);
    }

    /// <summary>International addresses keep only Address 1 and 2, like the Organization form.</summary>
    public ClientRequest ToModel()
    {
        return new ClientRequest
        {
            ClientRequestStatus = ClientRequestStatus.New,
            Name = Name.Trim(),
            DisplayName = TrimOrNull(DisplayName),
            OrganizationType = (OrganizationType)OrganizationTypeId,
            Address1 = Address1.Trim(),
            Address2 = TrimOrNull(Address2),
            Suite = IsInternational ? null : TrimOrNull(Suite),
            City = IsInternational ? null : TrimOrNull(City),
            State = IsInternational ? null : UsStateCode.Normalize(TrimOrNull(State)),
            Zip = IsInternational ? null : TrimOrNull(Zip),
            IsInternational = IsInternational,
            Phone = Phone.Trim(),
            Fax = TrimOrNull(Fax),
            ContactFirstName = ContactFirstName.Trim(),
            ContactLastName = ContactLastName.Trim(),
            ContactEmail = ContactEmail.Trim(),
            ContactPhone = TrimOrNull(ContactPhone),
            Website = TrimOrNull(Website),
            PropertyCount = PropertyCount,
            OfficeCount = OfficeCount,
            FeatureTypes = (FeatureTypeIds ?? []).Distinct().Select(featureTypeId => (FeatureType)featureTypeId).ToList()
        };
    }

    private static bool IsRequired(string? value, int maxLength) => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= maxLength;

    private static bool IsOptional(string? value, int maxLength) => string.IsNullOrWhiteSpace(value) || value.Trim().Length <= maxLength;

    private static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
