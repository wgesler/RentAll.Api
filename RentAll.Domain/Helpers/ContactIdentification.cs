using RentAll.Domain.Enums;

namespace RentAll.Domain.Helpers;

/// <summary>
/// Owner identification numbers (SSN / EIN): stored without hyphens, shown with them.
/// </summary>
public static class ContactIdentification
{
    public static string? NormalizeIdentificationNumber(string? value)
    {
        var stripped = (value ?? string.Empty).Trim().Replace("-", "", StringComparison.Ordinal);
        return string.IsNullOrWhiteSpace(stripped) ? null : stripped;
    }

    public static string? FormatIdentificationNumber(int? ownerIdTypeId, string? identificationNumber)
    {
        var normalized = NormalizeIdentificationNumber(identificationNumber);
        if (normalized == null)
            return null;

        if (normalized.Length == 9 && normalized.All(char.IsDigit))
        {
            if (ownerIdTypeId == (int)OwnerIdType.SocialSecurity)
                return $"{normalized[..3]}-{normalized[3..5]}-{normalized[5..]}";
            if (ownerIdTypeId == (int)OwnerIdType.EmployerIdentification)
                return $"{normalized[..2]}-{normalized[2..]}";
        }

        return normalized;
    }
}
