namespace RentAll.Domain.Models;

/// <summary>
/// The owner agreement fields a partner can send with a property (all optional).
/// </summary>
public sealed record ExternalPropertyAgreementValues(int? AgreementType, decimal? AgreementOwnerFlatRate, string? OwnerAgreementUrl, decimal? AgreementOwnerSplit, decimal? AgreementOfficeSplit)
{
    public bool HasAny => AgreementType.HasValue || AgreementOwnerFlatRate.HasValue || AgreementOwnerSplit.HasValue || AgreementOfficeSplit.HasValue || !string.IsNullOrWhiteSpace(OwnerAgreementUrl);
}
