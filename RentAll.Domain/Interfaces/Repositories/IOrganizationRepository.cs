using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Repositories;

public interface IOrganizationRepository
{
    #region Organization
    Task<IEnumerable<Organization>> GetOrganizationsAsync();
    Task<Organization?> GetOrganizationByIdAsync(Guid organizationId);
    Task<Organization?> GetByOrganizationCodeAsync(string organizationCode);
    Task<bool> ExistsByOrganizationCodeAsync(string organizationCode);

    Task<Organization> CreateAsync(Organization organization);
    Task<Organization> UpdateByIdAsync(Organization organization);
    Task DeleteOrganizationByIdAsync(Guid organizationId);
    #endregion

    #region Office
    Task<IEnumerable<Office>> GetOfficesByOrganizationIdAsync(Guid organizationId);
    Task<IEnumerable<Office>> GetOfficesByOfficeIdsAsync(Guid organizationId, string officeAccess);
    Task<Office?> GetOfficeByIdAsync(int officeId, Guid organizationId);
    Task<Office?> GetOfficeByOfficeCodeAsync(string officeCode, Guid organizationId);
    Task<bool> ExistsByOfficeCodeAsync(string officeCode, Guid organizationId);

    Task<Office> CreateAsync(Office office);
    Task<Office> UpdateByIdAsync(Office office);
    Task DeleteOfficeByIdAsync(int officeId);
    #endregion

    #region Accounting Offices
    Task<IEnumerable<AccountingOffice>> GetAccountingOfficesByOfficeIdsAsync(Guid organizationId, string officeIds);
    Task<IEnumerable<AccountingOffice>> GetAccountingOfficesByOrganizationIdAsync(Guid organizationId);
    Task<AccountingOffice?> GetAccountingOfficeByIdAsync(Guid organizationId, int officeId);

    Task<AccountingOffice> CreateAccountingAsync(AccountingOffice accountingOffice);
    Task<AccountingOffice> UpdateAccountingAsync(AccountingOffice accountingOffice);
    Task<AccountingOffice> UpdateAccountingOfficeWorkOrderNoByIdAsync(Guid organizationId, int officeId, int workOrderNo, Guid modifiedBy);
    Task<AccountingOffice> UpdateAccountingOfficeCheckNumberByIdAsync(Guid organizationId, int officeId, int currentCheckNumber, Guid modifiedBy);
    Task<AccountingOffice> UpdateAccountingOfficeCheckStockByIdAsync(Guid organizationId, int officeId, string? checkStockPath, Guid modifiedBy);
    Task SaveEncryptedAccountingOfficeBankAccountAsync(Guid organizationId, int officeId, byte[] encryptedBankAccount, string lastFour, Guid modifiedBy);
    Task<byte[]?> GetEncryptedAccountingOfficeBankAccountAsync(Guid organizationId, int officeId);
    Task DeleteAccountingOfficeByIdAsync(Guid organizationId, int officeId);
    Task<int> ClosePostingStatusThroughClosedEndDateAsync(Guid organizationId, int officeId, DateOnly closedEndDate, int closeStatusId, Guid modifiedBy);
    Task<int> ReopenSoftClosedPostingStatusAfterClosedEndDateAsync(Guid organizationId, int officeId, DateOnly closedEndDate, Guid modifiedBy);
    Task<int> ReopenHardClosedPostingStatusAfterClosedEndDateAsync(Guid organizationId, int officeId, DateOnly closedEndDate, Guid modifiedBy);
    #endregion

    #region Agents
    Task<IEnumerable<Agent>> GetAgentsByOrganizationIdAsync(Guid organizationId);
    Task<Agent?> GetAgentByIdAsync(Guid agentId, Guid organizationId);
    Task<Agent?> GetAgentByCodeAsync(string agentCode, Guid organizationId);
    Task<bool> ExistsAgentByCodeAsync(string agentCode, Guid organizationId);

    Task<Agent> CreateAgentAsync(Agent agent);
    Task<Agent> UpdateAgentByIdAsync(Agent agent);
    Task DeleteAgentByIdAsync(Guid agentId);
    #endregion

    #region Areas
    Task<IEnumerable<Area>> GetAreasByOfficeIdsAsync(Guid organizationId, string officeAccess);
    Task<Area?> GetAreaByIdAsync(int areaId, Guid organizationId);
    Task<Area?> GetAreaByCodeAsync(string areaCode, Guid organizationId, int? officeId);
    Task<bool> ExistsAreaByCodeAsync(string areaCode, Guid organizationId, int? officeId);

    Task<Area> CreateAreaAsync(Area area);
    Task<Area> UpdateAreaByIdAsync(Area area);
    Task DeleteAreaByIdAsync(int areaId);
    #endregion

    #region Buildings
    Task<IEnumerable<Building>> GetBuildingsByOfficeIdsAsync(Guid organizationId, string officeAccess);
    Task<Building?> GetBuildingByIdAsync(int buildingId, Guid organizationId);
    Task<Building?> GetBuildingByCodeAsync(string buildingCode, Guid organizationId, int? officeId);
    Task<bool> ExistsBuildingByCodeAsync(string buildingCode, Guid organizationId, int? officeId);

    Task<Building> CreateBuildingAsync(Building building);
    Task<Building> UpdateBuildingByIdAsync(Building building);
    Task DeleteBuildingByIdAsync(int buildingId);
    #endregion

    #region Features
    Task<IEnumerable<Feature>> GetFeaturesByOrganizationIdAsync(Guid organizationId);
    Task<Feature?> GetFeatureByIdAsync(int featureId, Guid organizationId);
    Task<bool> ExistsFeatureByOrganizationAndFeatureTypeAsync(Guid organizationId, int featureTypeId, int? excludeFeatureId = null);
    Task<Feature> CreateFeatureAsync(Feature feature);
    Task<Feature> UpdateFeatureByIdAsync(Feature feature);
    Task DeleteFeatureByIdAsync(int featureId);
    #endregion

    #region Client Requests
    Task<IEnumerable<ClientRequest>> GetClientRequestsAsync();
    Task<ClientRequest?> GetClientRequestByIdAsync(Guid clientRequestId);
    Task<ClientRequest> CreateClientRequestAsync(ClientRequest clientRequest);
    Task<ClientRequest?> UpdateClientRequestAsync(ClientRequest clientRequest, Guid modifiedBy);
    Task<ClientRequest?> UpdateClientRequestStatusAsync(Guid clientRequestId, ClientRequestStatus clientRequestStatus, Guid? organizationId, Guid modifiedBy);
    #endregion

    #region Pricing
    Task<Pricing?> GetPricingByOrganizationIdAsync(Guid organizationId);
    Task<IEnumerable<PricingOrganization>> GetPricingOrganizationsAsync();
    Task<IEnumerable<Feature>> GetFeaturesWithAccessAsync();
    Task UpdatePricingAsync(Pricing pricing, Guid modifiedBy);
    #endregion

    #region Partner Sharing
    Task<IEnumerable<OrganizationPartnerOption>> GetOrganizationsWithPartnerFeatureAsync(Guid organizationId);
    Task<IEnumerable<Guid>> GetPartnersInByOrganizationIdAsync(Guid organizationId);
    Task<IEnumerable<Guid>> GetPartnersOutByOrganizationIdAsync(Guid organizationId);
    Task AddPartnerInAsync(Guid organizationId, Guid partnerOrganizationId);
    Task DeletePartnerInAsync(Guid organizationId, Guid partnerOrganizationId);
    Task AddPartnerOutAsync(Guid organizationId, Guid partnerOrganizationId);
    Task DeletePartnerOutAsync(Guid organizationId, Guid partnerOrganizationId);
    Task DeletePartnerSharesByOrganizationIdAsync(Guid organizationId);
    #endregion

    #region ReservationStatusSettings
    Task<IEnumerable<ReservationStatusSetting>> GetReservationStatusSettingsByOrganizationIdAsync(Guid organizationId);
    Task<ReservationStatusSetting?> GetReservationStatusSettingAsync(Guid organizationId, int reservationStatusId);
    Task<ReservationStatusSetting?> UpdateReservationStatusSettingAsync(Guid organizationId, int reservationStatusId, bool isEnabled);
    #endregion

    #region Colors
    Task<IEnumerable<Colour>> GetColorsByOrganizationIdAsync(Guid organizationId);
    Task<Colour?> GetColorByIdAsync(int colorId, Guid organizationId);
    Task UpdateColorByIdAsync(Colour color);
    #endregion

    #region Branding
    Task<Branding?> GetBrandingByOrganizationIdAsync(Guid organizationId);
    Task<Branding> UpsertBrandingByOrganizationIdAsync(Branding branding, Guid modifiedBy);
    #endregion

    #region Regions
    Task<IEnumerable<Region>> GetRegionsByOfficeIdsAsync(Guid organizationId, string officeAccess);
    Task<Region?> GetRegionByIdAsync(int regionId, Guid organizationId);
    Task<Region?> GetRegionByCodeAsync(string regionCode, Guid organizationId, int? officeId);
    Task<bool> ExistsRegionByCodeAsync(string regionCode, Guid organizationId, int? officeId);

    Task<Region> CreateRegionAsync(Region region);
    Task<Region> UpdateRegionByIdAsync(Region region);
    Task DeleteRegionByIdAsync(int regionId);
    #endregion

    #region Terminology
    Task<IEnumerable<Terminology>> GetTerminologiesByOfficeIdsAsync(Guid organizationId, string officeAccess);
    Task<Terminology?> GetTerminologyByIdAsync(int termId, Guid organizationId);
    Task<Terminology?> GetTerminologyByTermAsync(string term, Guid organizationId, int officeId);

    Task<Terminology> CreateTerminologyAsync(Terminology terminology);
    Task<Terminology> UpdateTerminologyByIdAsync(Terminology terminology);
    Task DeleteTerminologyByIdAsync(int termId, Guid organizationId);
    #endregion

    #region State Forms
    Task<IEnumerable<StateForm>> GetStateFormsAsync(string organizationId, string stateCode);
    Task<StateForm?> GetStateFormByIdAsync(int stateFormId, string organizationId);

    Task<StateForm> CreateStateFormAsync(StateForm stateForm);
    Task<StateForm> UpdateStateFormByIdAsync(StateForm stateForm);
    Task DeleteStateFormByIdAsync(int stateFormId, string organizationId);
    #endregion

    #region Tracker Configuration
    Task<IEnumerable<TrackerContext>> GetTrackerContextsAsync();
    Task<TrackerContext?> GetTrackerContextByIdAsync(int trackerContextId);
    Task<TrackerContext> CreateTrackerContextAsync(TrackerContext trackerContext);
    Task<TrackerContext> UpdateTrackerContextByIdAsync(TrackerContext trackerContext);
    Task DeleteTrackerContextByIdAsync(int trackerContextId);

    Task<IEnumerable<TrackerDefinition>> GetTrackerDefinitionsByOfficeIdsAsync(Guid organizationId, string officeAccess, int? trackerContextId, bool includeInactive);
    Task<TrackerDefinition?> GetTrackerDefinitionByIdAsync(Guid trackerDefinitionId, Guid organizationId);
    Task<TrackerDefinition> CreateTrackerDefinitionAsync(TrackerDefinition trackerDefinition);
    Task<TrackerDefinition> UpdateTrackerDefinitionByIdAsync(TrackerDefinition trackerDefinition);
    Task DeleteTrackerDefinitionByIdAsync(Guid trackerDefinitionId, Guid organizationId);
    Task DeleteTrackerDefinitionsByOfficeIdAsync(Guid organizationId, int officeId);
    Task CopyTrackerDefinitionsByOfficeIdAsync(Guid organizationId, int sourceOfficeId, int targetOfficeId, Guid createdBy);

    Task<IEnumerable<TrackerDefinitionOption>> GetTrackerDefinitionOptionsByOfficeIdsAsync(Guid organizationId, string officeAccess, int? trackerContextId, bool includeInactive);
    Task<IEnumerable<TrackerDefinitionOption>> GetTrackerDefinitionOptionsByTrackerDefinitionIdAsync(Guid trackerDefinitionId, bool includeInactive);
    Task<TrackerDefinitionOption?> GetTrackerDefinitionOptionByIdAsync(Guid trackerDefinitionOptionId);
    Task<TrackerDefinitionOption> CreateTrackerDefinitionOptionAsync(TrackerDefinitionOption trackerDefinitionOption);
    Task<TrackerDefinitionOption> UpdateTrackerDefinitionOptionByIdAsync(TrackerDefinitionOption trackerDefinitionOption);
    Task DeleteTrackerDefinitionOptionByIdAsync(Guid trackerDefinitionOptionId);
    #endregion
}
