using Microsoft.Data.SqlClient;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Configuration;

namespace RentAll.Infrastructure.Repositories.Organizations;

public partial class OrganizationRepository
{
    #region Selects
    public async Task<IEnumerable<Organization>> GetOrganizationsAsync()
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<OrganizationEntity>("Organization.Organization_GetAll", null);

        if (res == null || !res.Any())
            return Enumerable.Empty<Organization>();

        return res.Select(ConvertEntityToModel);
    }

    public async Task<Organization?> GetOrganizationByIdAsync(Guid organizationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<OrganizationEntity>("Organization.Organization_GetById", new
        {
            OrganizationId = organizationId
        });

        if (res == null || !res.Any())
            return null;

        return ConvertEntityToModel(res.FirstOrDefault()!);
    }

    public async Task<Organization?> GetByOrganizationCodeAsync(string organizationCode)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<OrganizationEntity>("Organization.Organization_GetByCode", new
        {
            OrganizationCode = organizationCode
        });

        if (res == null || !res.Any())
            return null;

        return ConvertEntityToModel(res.FirstOrDefault()!);
    }

    public async Task<bool> ExistsByOrganizationCodeAsync(string organizationCode)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<OrganizationEntity>("Organization.Organization_GetByCode", new
        {
            OrganizationCode = organizationCode
        });

        return res != null && res.Any();
    }
    #endregion

    #region Creates
    public async Task<Organization> CreateAsync(Organization organization)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<OrganizationEntity>("Organization.Organization_Add", new
        {
            OrganizationId = organization.OrganizationId,
            OrganizationCode = organization.OrganizationCode,
            Name = organization.Name,
            DisplayName = organization.DisplayName,
            OrganizationTypeId = (int)organization.OrganizationType,
            Address1 = organization.Address1,
            Address2 = organization.Address2,
            Suite = organization.Suite,
            City = organization.City,
            State = organization.State,
            Zip = organization.Zip,
            Phone = organization.Phone,
            Fax = organization.Fax,
            ContactName = organization.ContactName,
            ContactEmail = organization.ContactEmail,
            Website = organization.Website,
            Domain = organization.Domain,
            LogoPath = organization.LogoPath,
            IsInternational = organization.IsInternational,
            CurrentInvoiceNo = organization.CurrentInvoiceNo,
            SendGridName = organization.SendGridName,
            SuffixKeyName = organization.SuffixKeyName,
            IsActive = organization.IsActive,
            IsDemo = organization.IsDemo,
            SingleOffice = organization.SingleOffice,
            CreatedBy = organization.CreatedBy
        });

        if (res == null || !res.Any())
            throw new Exception("Organization not created");

        return ConvertEntityToModel(res.FirstOrDefault()!);
    }
    #endregion

    #region Updates
    public async Task<Organization> UpdateByIdAsync(Organization organization)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<OrganizationEntity>("Organization.Organization_UpdateById", new
        {
            OrganizationId = organization.OrganizationId,
            OrganizationCode = organization.OrganizationCode,
            Name = organization.Name,
            DisplayName = organization.DisplayName,
            OrganizationTypeId = (int)organization.OrganizationType,
            Address1 = organization.Address1,
            Address2 = organization.Address2,
            Suite = organization.Suite,
            City = organization.City,
            State = organization.State,
            Zip = organization.Zip,
            Phone = organization.Phone,
            Fax = organization.Fax,
            ContactName = organization.ContactName,
            ContactEmail = organization.ContactEmail,
            Website = organization.Website,
            Domain = organization.Domain,
            LogoPath = organization.LogoPath,
            IsInternational = organization.IsInternational,
            CurrentInvoiceNo = organization.CurrentInvoiceNo,
            SendGridName = organization.SendGridName,
            SuffixKeyName = organization.SuffixKeyName,
            IsActive = organization.IsActive,
            IsDemo = organization.IsDemo,
            SingleOffice = organization.SingleOffice,
            ModifiedBy = organization.ModifiedBy
        });

        if (res == null || !res.Any())
            throw new Exception("Organization not found");

        return ConvertEntityToModel(res.FirstOrDefault()!);
    }
    #endregion

    #region Deletes
    public async Task DeleteOrganizationByIdAsync(Guid organizationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        await db.DapperProcExecuteAsync("Organization.Organization_DeleteById", new
        {
            OrganizationId = organizationId
        });
    }
    #endregion
}
