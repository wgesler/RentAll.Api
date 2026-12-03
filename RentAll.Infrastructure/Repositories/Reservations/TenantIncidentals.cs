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
