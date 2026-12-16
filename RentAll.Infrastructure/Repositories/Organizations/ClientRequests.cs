using Microsoft.Data.SqlClient;
using RentAll.Domain.Enums;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Configuration;

namespace RentAll.Infrastructure.Repositories.Organizations;

public partial class OrganizationRepository
{
    #region Client Requests
    public async Task<IEnumerable<ClientRequest>> GetClientRequestsAsync()
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<ClientRequestEntity>("Organization.ClientRequest_GetAll");
        return (res ?? []).Select(ConvertEntityToModel);
    }

    public async Task<ClientRequest?> GetClientRequestByIdAsync(Guid clientRequestId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<ClientRequestEntity>("Organization.ClientRequest_GetById", new
        {
            ClientRequestId = clientRequestId
        });
        var entity = res?.FirstOrDefault();
        return entity == null ? null : ConvertEntityToModel(entity);
    }

    public async Task<ClientRequest> CreateClientRequestAsync(ClientRequest clientRequest)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<ClientRequestEntity>("Organization.ClientRequest_Add", new
        {
            Name = clientRequest.Name,
            DisplayName = clientRequest.DisplayName,
            OrganizationTypeId = (int)clientRequest.OrganizationType,
            Address1 = clientRequest.Address1,
            Address2 = clientRequest.Address2,
            Suite = clientRequest.Suite,
            City = clientRequest.City,
            State = clientRequest.State,
            Zip = clientRequest.Zip,
            IsInternational = clientRequest.IsInternational,
            Phone = clientRequest.Phone,
            Fax = clientRequest.Fax,
            ContactFirstName = clientRequest.ContactFirstName,
            ContactLastName = clientRequest.ContactLastName,
            ContactEmail = clientRequest.ContactEmail,
            ContactPhone = clientRequest.ContactPhone,
            Website = clientRequest.Website,
            LogoPath = clientRequest.LogoPath,
            PropertyCount = clientRequest.PropertyCount,
            OfficeCount = clientRequest.OfficeCount,
            FeatureTypeIds = string.Join(",", clientRequest.FeatureTypes.Select(featureType => (int)featureType))
        });

        var entity = res?.FirstOrDefault() ?? throw new Exception("Client request not created");
        return ConvertEntityToModel(entity);
    }

    public async Task<ClientRequest?> UpdateClientRequestAsync(ClientRequest clientRequest, Guid modifiedBy)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<ClientRequestEntity>("Organization.ClientRequest_UpdateById", new
        {
            ClientRequestId = clientRequest.ClientRequestId,
            Name = clientRequest.Name,
            DisplayName = clientRequest.DisplayName,
            Address1 = clientRequest.Address1,
            Address2 = clientRequest.Address2,
            Suite = clientRequest.Suite,
            City = clientRequest.City,
            State = clientRequest.State,
            Zip = clientRequest.Zip,
            IsInternational = clientRequest.IsInternational,
            Phone = clientRequest.Phone,
            Fax = clientRequest.Fax,
            ContactFirstName = clientRequest.ContactFirstName,
            ContactLastName = clientRequest.ContactLastName,
            ContactEmail = clientRequest.ContactEmail,
            ContactPhone = clientRequest.ContactPhone,
            Website = clientRequest.Website,
            LogoPath = clientRequest.LogoPath,
            PropertyCount = clientRequest.PropertyCount,
            OfficeCount = clientRequest.OfficeCount,
            FeatureTypeIds = string.Join(",", clientRequest.FeatureTypes.Select(featureType => (int)featureType)),
            ModifiedBy = modifiedBy
        });
        var entity = res?.FirstOrDefault();
        return entity == null ? null : ConvertEntityToModel(entity);
    }

    public async Task<ClientRequest?> UpdateClientRequestStatusAsync(Guid clientRequestId, ClientRequestStatus clientRequestStatus, Guid? organizationId, Guid modifiedBy)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<ClientRequestEntity>("Organization.ClientRequest_UpdateStatus", new
        {
            ClientRequestId = clientRequestId,
            ClientRequestStatusId = (int)clientRequestStatus,
            OrganizationId = organizationId,
            ModifiedBy = modifiedBy
        });
        var entity = res?.FirstOrDefault();
        return entity == null ? null : ConvertEntityToModel(entity);
    }
    #endregion
}
