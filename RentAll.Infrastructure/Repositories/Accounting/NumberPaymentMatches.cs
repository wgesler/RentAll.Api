using Microsoft.Data.SqlClient;
using RentAll.Domain.Models.Accounting;
using RentAll.Infrastructure.Configuration;
using RentAll.Infrastructure.Entities.Accounting;

namespace RentAll.Infrastructure.Repositories.Accounting;

public partial class AccountingRepository
{
    public async Task<IReadOnlyList<NumberPaymentMatch>> GetPaymentsByNumberTxIdsAsync(Guid organizationId, int officeId, IEnumerable<long> numberTxIds)
    {
        var ids = numberTxIds.Where(id => id > 0 && id <= int.MaxValue).Distinct().ToList();
        if (ids.Count == 0)
            return [];

        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<NumberPaymentMatchEntity>("Accounting.Payment_GetByNumberTxIds", new
        {
            OrganizationId = organizationId,
            OfficeId = officeId,
            NumberTxIds = string.Join(",", ids)
        });

        return (res ?? []).Select(entity => new NumberPaymentMatch
        {
            PaymentId = entity.PaymentId,
            PaymentCode = entity.PaymentCode,
            PaymentDate = entity.PaymentDate,
            Amount = entity.Amount,
            NumberTxId = entity.NumberTxId,
            IsActive = entity.IsActive,
            InvoiceCodes = entity.InvoiceCodes
        }).ToList();
    }
}
