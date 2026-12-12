using Microsoft.Data.SqlClient;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Configuration;

namespace RentAll.Infrastructure.Repositories.Reservations;

public partial class ReservationRepository
{
    public async Task<IEnumerable<ReservationPayment>> GetReservationPaymentsByReservationIdAsync(Guid organizationId, Guid reservationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<ReservationPaymentEntity>("Property.ReservationPayment_GetByReservationId", new
        {
            OrganizationId = organizationId,
            ReservationId = reservationId
        });

        if (res == null || !res.Any())
            return Enumerable.Empty<ReservationPayment>();

        return res.Select(ConvertEntityToModel);
    }

    public async Task<ReservationPayment?> GetReservationPaymentByIdAsync(int reservationPaymentId, Guid organizationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<ReservationPaymentEntity>("Property.ReservationPayment_GetById", new
        {
            ReservationPaymentId = reservationPaymentId,
            OrganizationId = organizationId
        });

        var entity = res?.FirstOrDefault();
        return entity == null ? null : ConvertEntityToModel(entity);
    }

    public async Task<ReservationPayment> CreateReservationPaymentAsync(ReservationPayment payment)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<ReservationPaymentEntity>("Property.ReservationPayment_Add", new
        {
            OrganizationId = payment.OrganizationId,
            ReservationId = payment.ReservationId,
            Amount = payment.Amount,
            StartDate = payment.StartDate,
            EndDate = payment.EndDate,
            CreatedBy = payment.CreatedBy
        });

        var entity = res?.FirstOrDefault()
            ?? throw new InvalidOperationException("Reservation payment not created");

        return ConvertEntityToModel(entity);
    }

    public async Task<ReservationPayment> UpdateReservationPaymentByIdAsync(ReservationPayment payment)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<ReservationPaymentEntity>("Property.ReservationPayment_UpdateById", new
        {
            ReservationPaymentId = payment.ReservationPaymentId,
            OrganizationId = payment.OrganizationId,
            ReservationId = payment.ReservationId,
            Amount = payment.Amount,
            StartDate = payment.StartDate,
            EndDate = payment.EndDate,
            ModifiedBy = payment.ModifiedBy
        });

        var entity = res?.FirstOrDefault()
            ?? throw new InvalidOperationException("Reservation payment not found");

        return ConvertEntityToModel(entity);
    }

    public async Task DeleteReservationPaymentByIdAsync(int reservationPaymentId, Guid organizationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        await db.DapperProcExecuteAsync("Property.ReservationPayment_DeleteById", new
        {
            ReservationPaymentId = reservationPaymentId,
            OrganizationId = organizationId
        });
    }

    private static ReservationPayment ConvertEntityToModel(ReservationPaymentEntity e)
    {
        return new ReservationPayment
        {
            ReservationPaymentId = e.ReservationPaymentId,
            OrganizationId = e.OrganizationId,
            ReservationId = e.ReservationId,
            Amount = e.Amount,
            StartDate = e.StartDate,
            EndDate = e.EndDate,
            CreatedOn = e.CreatedOn,
            CreatedBy = e.CreatedBy,
            CreatedByName = e.CreatedByName,
            ModifiedOn = e.ModifiedOn,
            ModifiedBy = e.ModifiedBy,
            ModifiedByName = e.ModifiedByName
        };
    }
}
