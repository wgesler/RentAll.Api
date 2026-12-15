using Microsoft.Data.SqlClient;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Configuration;

namespace RentAll.Infrastructure.Repositories.Organizations;

public partial class OrganizationRepository
{
    #region Selects
    public async Task<Pricing?> GetPricingAsync()
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<PricingEntity>("Organization.Pricing_Get", new { });

        if (res == null || !res.Any())
            return null;

        return ConvertEntityToModel(res.FirstOrDefault()!);
    }

    public async Task<IEnumerable<PricingFeature>> GetPricingFeaturesAsync()
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<PricingFeatureEntity>("Organization.PricingFeature_GetAll", new { });

        if (res == null || !res.Any())
            return Enumerable.Empty<PricingFeature>();

        return res.Select(ConvertEntityToModel);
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
    public async Task<Pricing> UpdatePricingAsync(Pricing pricing, Guid modifiedBy)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<PricingEntity>("Organization.Pricing_Update", new
        {
            IncludedProperties = pricing.IncludedProperties,
            PropertyPrice = pricing.PropertyPrice,
            IncludedOffices = pricing.IncludedOffices,
            OfficePrice = pricing.OfficePrice,
            ModifiedBy = modifiedBy
        });

        if (res == null || !res.Any())
            throw new Exception("Pricing not updated");

        return ConvertEntityToModel(res.FirstOrDefault()!);
    }

    public async Task<PricingFeature> UpsertPricingFeatureAsync(PricingFeature pricingFeature, Guid modifiedBy)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<PricingFeatureEntity>("Organization.PricingFeature_Upsert", new
        {
            FeatureTypeId = (int)pricingFeature.FeatureTypeId,
            MonthlyPrice = pricingFeature.MonthlyPrice,
            ModifiedBy = modifiedBy
        });

        if (res == null || !res.Any())
            throw new Exception("Pricing feature not updated");

        return ConvertEntityToModel(res.FirstOrDefault()!);
    }
    #endregion
}
