namespace RentAll.Domain.Enums;

/// <summary>
/// Result of an external (API key) intake. The controller turns each one into its response.
/// </summary>
public enum ExternalIntakeStatus
{
    Saved = 0,
    InvalidOrganization = 1,
    InvalidApiKey = 2,
    InvalidOffice = 3,
    SaveFailed = 4
}
