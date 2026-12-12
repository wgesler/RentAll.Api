using RentAll.Domain.Enums;
using RentAll.Domain.Models.Leads;

namespace RentAll.Domain.Interfaces.Managers;

public interface ILeadManager
{
    Task<(LeadOwnerFormShare Share, string Token)> CreateOwnerFormShareLinkAsync(int ownerId, Guid organizationId);
    Task<OwnerAgreementInformation> UpsertOwnerAgreementInformationAsync(OwnerAgreementInformation agreementInformation, Guid organizationId);
    Task<OwnerInventoryInformation> UpsertOwnerInventoryInformationAsync(OwnerInventoryInformation inventoryInformation, int ownerId, Guid organizationId);
    Task<ExternalIntakeStatus> CreateExternalGeneralLeadAsync(LeadGeneral lead, string? apiKey);
    Task<ExternalIntakeStatus> CreateExternalRentalLeadAsync(LeadRental lead, string? apiKey);
    Task<ExternalIntakeStatus> CreateExternalPartnerLeadAsync(LeadPartner lead, string? apiKey);
    Task<ExternalIntakeStatus> CreateExternalOwnerLeadAsync(LeadOwner lead, string? apiKey);
    Task<(LeadOwnerFormShare? Share, LeadOwner? Owner, bool TokenMissing)> GetOwnerFromFormTokenAsync(string? token);
    Task<(LeadOwner Owner, OwnerInventoryInformation Inventory)> SaveOwnerFormAsync(LeadOwner owner, Action<OwnerInventoryInformation> applyForm, Guid currentUser);
}
