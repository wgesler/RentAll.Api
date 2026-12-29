using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using System.Data;

namespace RentAll.Infrastructure.Configuration;

public interface IDatabaseConnectionFactory
{
    IDbConnection CreateConnection();
}

public class DatabaseConnectionFactory : IDatabaseConnectionFactory
{
    private readonly string _connectionString;

    // Same connection the repositories use (AppSettings.GetRentAllConnectionString), so /health only passes when they can connect too.
    public DatabaseConnectionFactory(IOptions<AppSettings> appSettings)
    {
        _connectionString = appSettings.Value.GetRentAllConnectionString();
    }

    public IDbConnection CreateConnection()
    {
        return new SqlConnection(_connectionString);
    }
}
