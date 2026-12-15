using RentAll.Domain.Enums;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Common;

namespace RentAll.Domain.Interfaces.Managers
{
    public interface IOrganizationManager
    {
        Task<string> GenerateEntityCodeAsync();
        Task<string> GenerateEntityCodeAsync(Guid organizationId, EntityType entityType);
        Task<IReadOnlyList<CodeSequence>> GetCodeSequencesAsync(Guid organizationId);
        Task ResetEntityCodeSequenceAsync(Guid organizationId, EntityType entityType, int nextNumber = 0);
        Task<List<StateForm>> GetOwnerFormStateFormsAsync(Guid organizationId, string ownerStateCode, string? stateCode);
        Task<PricingOverview> GetPricingOverviewAsync();
        Task<PricingOverview> UpdatePricingAsync(Pricing pricing, IReadOnlyList<PricingFeature> features, Guid modifiedBy);
    }
}
