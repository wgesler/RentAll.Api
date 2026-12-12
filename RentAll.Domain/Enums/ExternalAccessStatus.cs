namespace RentAll.Domain.Enums;

/// <summary>
/// Result of the access check for the external (API key) endpoints. The controller turns each one into its response.
/// </summary>
public enum ExternalAccessStatus
{
    Allowed = 0,
    InvalidOrganization = 1,
    InvalidApiKey = 2,
    InvalidOffice = 3,
    VendorRequired = 4,
    InvalidVendor = 5
}
