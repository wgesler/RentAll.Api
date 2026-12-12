using Microsoft.Data.SqlClient;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Configuration;

namespace RentAll.Infrastructure.Repositories.Reservations;

public partial class ReservationRepository
{
    public async Task<IEnumerable<RentHistory>> GetRentHistoryByReservationIdAsync(Guid organizationId, Guid reservationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<RentHistoryEntity>("Property.RentHistory_GetByReservationId", new
        {
            OrganizationId = organizationId,
            ReservationId = reservationId
        });

        if (res == null || !res.Any())
            return Enumerable.Empty<RentHistory>();

        return res.Select(ConvertEntityToModel);
    }

    public async Task<RentHistory?> GetRentHistoryByIdAsync(int rentHistoryId, Guid organizationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<RentHistoryEntity>("Property.RentHistory_GetById", new
        {
            RentHistoryId = rentHistoryId,
            OrganizationId = organizationId
        });

        var entity = res?.FirstOrDefault();
        return entity == null ? null : ConvertEntityToModel(entity);
    }

    public async Task<RentHistory> CreateRentHistoryAsync(RentHistory rentHistory)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<RentHistoryEntity>("Property.RentHistory_Add", new
        {
            OrganizationId = rentHistory.OrganizationId,
            ReservationId = rentHistory.ReservationId,
            Amount = rentHistory.Amount,
            StartDate = rentHistory.StartDate,
            EndDate = rentHistory.EndDate,
            CreatedBy = rentHistory.CreatedBy
        });

        var entity = res?.FirstOrDefault()
            ?? throw new InvalidOperationException("Rent history not created");

        return ConvertEntityToModel(entity);
    }

    public async Task<RentHistory> UpdateRentHistoryByIdAsync(RentHistory rentHistory)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<RentHistoryEntity>("Property.RentHistory_UpdateById", new
        {
            RentHistoryId = rentHistory.RentHistoryId,
            OrganizationId = rentHistory.OrganizationId,
            ReservationId = rentHistory.ReservationId,
            Amount = rentHistory.Amount,
            StartDate = rentHistory.StartDate,
            EndDate = rentHistory.EndDate,
            ModifiedBy = rentHistory.ModifiedBy
        });

        var entity = res?.FirstOrDefault()
            ?? throw new InvalidOperationException("Rent history not found");

        return ConvertEntityToModel(entity);
    }

    public async Task DeleteRentHistoryByIdAsync(int rentHistoryId, Guid organizationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        await db.DapperProcExecuteAsync("Property.RentHistory_DeleteById", new
        {
            RentHistoryId = rentHistoryId,
            OrganizationId = organizationId
        });
    }

    private static RentHistory ConvertEntityToModel(RentHistoryEntity e)
    {
        return new RentHistory
        {
            RentHistoryId = e.RentHistoryId,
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
