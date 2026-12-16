using Microsoft.Data.SqlClient;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Configuration;

namespace RentAll.Infrastructure.Repositories.Organizations;

public partial class OrganizationRepository
{
    #region Selects
    public async Task<Pricing?> GetPricingByOrganizationIdAsync(Guid organizationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<PricingEntity>("Organization.Pricing_GetByOrganizationId", new
        {
            OrganizationId = organizationId
        });

        if (res == null || !res.Any())
            return null;

        var pricing = ConvertEntityToModel(res.FirstOrDefault()!);

        var features = await db.DapperProcQueryAsync<PricingFeatureEntity>("Organization.PricingFeature_GetByOrganizationId", new
        {
            OrganizationId = pricing.OrganizationId
        });
        pricing.Features = (features ?? []).Select(ConvertEntityToModel).ToList();

        var maintenanceTiers = await db.DapperProcQueryAsync<PricingMaintenanceTierEntity>("Organization.PricingMaintenanceTier_GetByOrganizationId", new
        {
            OrganizationId = pricing.OrganizationId
        });
        pricing.MaintenanceTiers = (maintenanceTiers ?? []).Select(ConvertEntityToModel).ToList();

        var propertyTiers = await db.DapperProcQueryAsync<PricingPropertyTierEntity>("Organization.PricingPropertyTier_GetByOrganizationId", new
        {
            OrganizationId = pricing.OrganizationId
        });
        pricing.PropertyTiers = (propertyTiers ?? []).Select(ConvertEntityToModel).ToList();

        return pricing;
    }

    public async Task<IEnumerable<PricingOrganization>> GetPricingOrganizationsAsync()
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<PricingOrganizationEntity>("Organization.Pricing_GetOrganizationStats", new { });

        if (res == null || !res.Any())
            return Enumerable.Empty<PricingOrganization>();

        return res.Select(ConvertEntityToModel);
    }

    public async Task<IEnumerable<Feature>> GetFeaturesWithAccessAsync()
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<FeatureEntity>("Organization.Feature_GetAllWithAccess", new { });

        if (res == null || !res.Any())
            return Enumerable.Empty<Feature>();

        return res.Select(ConvertEntityToModel);
    }
    #endregion

    #region Updates
    public async Task UpdatePricingAsync(Pricing pricing, Guid modifiedBy)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        await db.OpenAsync();
        await using var transaction = await db.BeginTransactionAsync();

        try
        {
            await db.DapperProcExecuteAsync("Organization.Pricing_UpsertByOrganizationId", new
            {
                OrganizationId = pricing.OrganizationId,
                IncludedOffices = pricing.IncludedOffices,
                OfficePrice = pricing.OfficePrice,
                NegotiatedDiscount = pricing.NegotiatedDiscount,
                FixedMonthlyFee = pricing.FixedMonthlyFee,
                ModifiedBy = modifiedBy
            }, transaction: transaction);

            foreach (var feature in pricing.Features)
            {
                await db.DapperProcExecuteAsync("Organization.PricingFeature_Upsert", new
                {
                    OrganizationId = pricing.OrganizationId,
                    FeatureTypeId = (int)feature.FeatureTypeId,
                    MonthlyPrice = feature.MonthlyPrice,
                    ModifiedBy = modifiedBy
                }, transaction: transaction);
            }

            var currentMaintenanceTiers = await db.DapperProcQueryAsync<PricingMaintenanceTierEntity>("Organization.PricingMaintenanceTier_GetByOrganizationId", new
            {
                OrganizationId = pricing.OrganizationId
            }, transaction: transaction);

            foreach (var tier in pricing.MaintenanceTiers)
            {
                await db.DapperProcExecuteAsync("Organization.PricingMaintenanceTier_Upsert", new
                {
                    OrganizationId = pricing.OrganizationId,
                    FromProperties = tier.FromProperties,
                    MonthlyPrice = tier.MonthlyPrice,
                    ModifiedBy = modifiedBy
                }, transaction: transaction);
            }

            var maintenanceTiersToDelete = (currentMaintenanceTiers ?? []).Select(tier => tier.FromProperties).Except(pricing.MaintenanceTiers.Select(tier => tier.FromProperties)).ToList();
            foreach (var fromProperties in maintenanceTiersToDelete)
            {
                await db.DapperProcExecuteAsync("Organization.PricingMaintenanceTier_Delete", new
                {
                    OrganizationId = pricing.OrganizationId,
                    FromProperties = fromProperties
                }, transaction: transaction);
            }

            var currentPropertyTiers = await db.DapperProcQueryAsync<PricingPropertyTierEntity>("Organization.PricingPropertyTier_GetByOrganizationId", new
            {
                OrganizationId = pricing.OrganizationId
            }, transaction: transaction);

            foreach (var tier in pricing.PropertyTiers)
            {
                await db.DapperProcExecuteAsync("Organization.PricingPropertyTier_Upsert", new
                {
                    OrganizationId = pricing.OrganizationId,
                    FromProperties = tier.FromProperties,
                    PropertyPrice = tier.PropertyPrice,
                    InactivePropertyPrice = tier.InactivePropertyPrice,
                    ModifiedBy = modifiedBy
                }, transaction: transaction);
            }

            var propertyTiersToDelete = (currentPropertyTiers ?? []).Select(tier => tier.FromProperties).Except(pricing.PropertyTiers.Select(tier => tier.FromProperties)).ToList();
            foreach (var fromProperties in propertyTiersToDelete)
            {
                await db.DapperProcExecuteAsync("Organization.PricingPropertyTier_Delete", new
                {
                    OrganizationId = pricing.OrganizationId,
                    FromProperties = fromProperties
                }, transaction: transaction);
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
    #endregion
}
