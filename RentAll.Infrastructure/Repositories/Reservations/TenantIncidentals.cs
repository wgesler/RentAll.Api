using Microsoft.Data.SqlClient;
using RentAll.Domain.Enums;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Configuration;
using RentAll.Infrastructure.Entities.Reservations;

namespace RentAll.Infrastructure.Repositories.Reservations
{
    public partial class ReservationRepository
    {
        #region Tenant Incidentals
        public async Task<TenantIncidentals?> GetTenantIncidentalsByReservationIdAsync(Guid reservationId, Guid organizationId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var rows = await db.DapperProcQueryAsync<TenantIncidentalsEntity>("Property.TenantIncidentals_GetByReservationId", new
            {
                ReservationId = reservationId,
                OrganizationId = organizationId
            });
            return MapTenantIncidentals(rows?.FirstOrDefault());
        }

        /// <summary>The Tenant Incidentals records where the contact is the tenant (one per reservation).</summary>
        public async Task<IReadOnlyList<TenantIncidentals>> GetTenantIncidentalsByTenantContactIdAsync(Guid tenantContactId, Guid organizationId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var rows = await db.DapperProcQueryAsync<TenantIncidentalsEntity>("Property.TenantIncidentals_GetByTenantContactId", new
            {
                TenantContactId = tenantContactId,
                OrganizationId = organizationId
            });
            return (rows ?? Enumerable.Empty<TenantIncidentalsEntity>()).Select(MapTenantIncidentals).Where(t => t != null).Select(t => t!).ToList();
        }

        /// <summary>
        /// The contact's current reservation (arrived, not departed), otherwise their next one: as one of its contacts, or
        /// as its Tenant Incidentals tenant (IsTenant). Null when they have neither.
        /// </summary>
        public async Task<(Guid ReservationId, bool IsTenant)?> GetCurrentReservationForContactAsync(Guid contactId, Guid organizationId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            var rows = await db.DapperProcQueryAsync<CurrentReservationForContactEntity>("Property.Reservation_GetCurrentForContact", new
            {
                ContactId = contactId,
                OrganizationId = organizationId
            });
            var row = rows?.FirstOrDefault();
            return row == null ? null : (row.ReservationId, row.IsTenant);
        }

        private sealed class CurrentReservationForContactEntity
        {
            public Guid ReservationId { get; set; }
            public bool IsTenant { get; set; }
        }

        /// <summary>Adds the reservation's tenant incidentals, or updates the one it has.</summary>
        public async Task<TenantIncidentals> SaveTenantIncidentalsAsync(TenantIncidentals model, Guid currentUser)
        {
            var existing = await GetTenantIncidentalsByReservationIdAsync(model.ReservationId, model.OrganizationId);

            await using var db = new SqlConnection(_dbConnectionString);
            IEnumerable<TenantIncidentalsEntity>? rows;
            if (existing == null)
            {
                rows = await db.DapperProcQueryAsync<TenantIncidentalsEntity>("Property.TenantIncidentals_Add", new
                {
                    OrganizationId = model.OrganizationId,
                    ReservationId = model.ReservationId,
                    TenantContactId = model.TenantContactId,
                    BillingMethodId = (int)model.BillingMethod,
                    BillingTypeId = (int)model.BillingType,
                    BillingRate = model.BillingRate,
                    InvoiceMethodId = (int)model.InvoiceMethod,
                    CreatedBy = currentUser
                });
            }
            else
            {
                rows = await db.DapperProcQueryAsync<TenantIncidentalsEntity>("Property.TenantIncidentals_UpdateById", new
                {
                    TenantIncidentalsId = existing.TenantIncidentalsId,
                    OrganizationId = model.OrganizationId,
                    TenantContactId = model.TenantContactId,
                    BillingMethodId = (int)model.BillingMethod,
                    BillingTypeId = (int)model.BillingType,
                    BillingRate = model.BillingRate,
                    InvoiceMethodId = (int)model.InvoiceMethod,
                    ModifiedBy = currentUser
                });
            }

            return MapTenantIncidentals(rows?.FirstOrDefault()) ?? throw new Exception("Tenant incidentals not saved");
        }

        public async Task DeleteTenantIncidentalsAsync(Guid tenantIncidentalsId, Guid organizationId)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            await db.DapperProcExecuteAsync("Property.TenantIncidentals_DeleteById", new
            {
                TenantIncidentalsId = tenantIncidentalsId,
                OrganizationId = organizationId
            });
        }

        /// <summary>Turns off the reservation's Tenant Pays flags (pets, maid service, extra fee lines).</summary>
        public async Task ClearTenantPaysAsync(Guid reservationId, Guid organizationId, Guid modifiedBy)
        {
            await using var db = new SqlConnection(_dbConnectionString);
            await db.DapperProcExecuteAsync("Property.Reservation_ClearTenantPays", new
            {
                ReservationId = reservationId,
                OrganizationId = organizationId,
                ModifiedBy = modifiedBy
            });
        }

        private static TenantIncidentals? MapTenantIncidentals(TenantIncidentalsEntity? e)
        {
            if (e == null)
                return null;

            return new TenantIncidentals
            {
                TenantIncidentalsId = e.TenantIncidentalsId,
                OrganizationId = e.OrganizationId,
                ReservationId = e.ReservationId,
                TenantContactId = e.TenantContactId,
                TenantContactName = e.TenantContactName,
                BillingMethod = (BillingMethod)e.BillingMethodId,
                BillingType = (BillingType)e.BillingTypeId,
                BillingRate = e.BillingRate,
                InvoiceMethod = (InvoiceMethod)e.InvoiceMethodId,
                CreatedOn = e.CreatedOn,
                CreatedBy = e.CreatedBy,
                ModifiedOn = e.ModifiedOn,
                ModifiedBy = e.ModifiedBy
            };
        }
        #endregion
    }
}
