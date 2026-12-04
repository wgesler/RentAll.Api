using Microsoft.Data.SqlClient;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Configuration;

namespace RentAll.Infrastructure.Repositories.Contacts
{
    public partial class ContactRepository : IContactRepository
    {
        public async Task<IEnumerable<Contact>> GetContactsByOfficeIdAsync(Guid organizationId, string officeAccess)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<ContactEntity>("Organization.Contact_GetAllByOfficeIds", new
            {
                OrganizationId = organizationId,
                Offices = officeAccess
            });

            if (res == null || !res.Any())
                return Enumerable.Empty<Contact>();

            return res.Select(ConvertEntityToModel);
        }

        public async Task<IEnumerable<Contact>> GetExternalContactsByOfficeAsync(Guid organizationId, int officeId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<ContactEntity>("Organization.Contact_GetByExternalRefNo", new
            {
                OrganizationId = organizationId,
                OfficeId = officeId
            });

            if (res == null || !res.Any())
                return Enumerable.Empty<Contact>();

            return res.Select(ConvertEntityToModel);
        }

        public async Task<IEnumerable<Contact>> GetContactsByOrganizationIdAsync(Guid organizationId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<ContactEntity>("Organization.Contact_GetAll", new
            {
                OrganizationId = organizationId
            });

            if (res == null || !res.Any())
                return Enumerable.Empty<Contact>();

            return res.Select(ConvertEntityToModel);
        }

        public async Task<IEnumerable<Contact>> GetContactsByContactTypeIdAsync(int contactTypeId, Guid organizationId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<ContactEntity>("Organization.Contact_GetByContactTypeId", new
            {
                ContactTypeId = contactTypeId,
                OrganizationId = organizationId
            });

            if (res == null || !res.Any())
                return Enumerable.Empty<Contact>();

            return res.Select(ConvertEntityToModel);
        }

        public async Task<Contact?> GetContactByIdAsync(Guid contactId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<ContactEntity>("Organization.Contact_GetById", new
            {
                ContactId = contactId
            });

            if (res == null || !res.Any())
                return null;

            return ConvertEntityToModel(res.FirstOrDefault()!);
        }

        public async Task<Contact?> GetContactByIdsAsync(Guid contactId, Guid organizationId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<ContactEntity>("Organization.Contact_GetByIds", new
            {
                ContactId = contactId,
                OrganizationId = organizationId
            });

            if (res == null || !res.Any())
                return null;

            return ConvertEntityToModel(res.FirstOrDefault()!);
        }

        public async Task<Contact?> GetContactByLeadAsync(Guid organizationId, string officeAccess, int? leadOwnerId, string? firstName, string? lastName, string? address)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<ContactEntity>("Organization.Contact_GetByLead", new
            {
                OrganizationId = organizationId,
                Offices = officeAccess,
                LeadOwnerId = leadOwnerId,
                FirstName = firstName,
                LastName = lastName,
                Address = address
            });

            if (res == null || !res.Any())
                return null;

            return ConvertEntityToModel(res.FirstOrDefault()!);
        }

        public async Task<Contact?> GetContactByEmailAsync(string email, Guid organizationId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<ContactEntity>("Organization.Contact_GetByEmail", new
            {
                Email = email,
                OrganizationId = organizationId
            });

            if (res == null || !res.Any())
                return null;

            return ConvertEntityToModel(res.FirstOrDefault()!);
        }

        public async Task<IReadOnlyList<Contact>> GetContactsByExternalRefNoAsync(Guid organizationId, string externalRefNo)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<ContactEntity>("Organization.Contact_GetByOrganizationAndExternalRefNo", new
            {
                OrganizationId = organizationId,
                ExternalRefNo = externalRefNo
            });

            if (res == null || !res.Any())
                return [];

            return res.Select(ConvertEntityToModel).ToList();
        }

        public async Task<IReadOnlyList<Contact>> GetContactsByEmailAndEntityTypeAsync(Guid organizationId, string email, int entityTypeId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<ContactEntity>("Organization.Contact_GetByOrganizationAndEmailAndEntityType", new
            {
                OrganizationId = organizationId,
                Email = email,
                EntityTypeId = entityTypeId
            });

            if (res == null || !res.Any())
                return [];

            return res.Select(ConvertEntityToModel).ToList();
        }

        public async Task<Contact?> GetContactByContactCodeAsync(string contactCode, Guid organizationId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var res = await db.DapperProcQueryAsync<ContactEntity>("Organization.Contact_GetByCode", new
            {
                ContactCode = contactCode,
                OrganizationId = organizationId
            });

            if (res == null || !res.Any())
                return null;

            return ConvertEntityToModel(res.FirstOrDefault()!);
        }

        public async Task<bool> ExistsByContactCodeAsync(string contactCode, Guid organizationId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var result = await db.DapperProcQueryScalarAsync<int>("Organization.Contact_ExistsByCode", new
            {
                ContactCode = contactCode,
                OrganizationId = organizationId
            });

            return result == 1;
        }
    }
}
