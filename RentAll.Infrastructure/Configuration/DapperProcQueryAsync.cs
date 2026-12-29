using Dapper;
using Microsoft.Data.SqlClient;
using RentAll.Domain.Constants;
using System.Data;
using System.Reflection;

namespace RentAll.Infrastructure.Configuration;

public static class SqlConnectionExtensions
{
    private static string? _errorLogConnectionString;

    static SqlConnectionExtensions() => DapperDateOnlyTypeHandlers.EnsureRegistered();

    /// <summary>
    /// The connection the Database Error Log is written with, set at startup. A connection that has been opened no longer returns its password,
    /// so its own connection string cannot be reused with a SQL login. The separate application name gives the log its own connection pool.
    /// </summary>
    public static void UseErrorLogConnection(string connectionString)
    {
        _errorLogConnectionString = new SqlConnectionStringBuilder(connectionString) { ApplicationName = "RentAll Database Error Log" }.ConnectionString;
    }

    public static async Task<IEnumerable<T>?> DapperProcQueryAsync<T>(
        this SqlConnection connection,
        string procedureName,
        object? parameters = null,
        int? commandTimeout = null,
        IDbTransaction? transaction = null)
    {
        try
        {
            var result = await connection.QueryAsync<T>(
                sql: procedureName,
                param: parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: commandTimeout,
                transaction: transaction
            );

            return result;
        }
        catch (Exception ex)
        {
            await TryLogDatabaseErrorAsync(connection, procedureName, parameters, ex);
            throw new InvalidOperationException($"{DatabaseErrorConstants.ProcedureErrorText} '{procedureName}': {ex.Message}", ex);
        }
    }

    public static async Task<T?> DapperProcQueryScalarAsync<T>(
        this SqlConnection connection,
        string procedureName,
        object? parameters = null,
        int? commandTimeout = null,
        IDbTransaction? transaction = null)
    {
        try
        {
            var result = await connection.QueryFirstOrDefaultAsync<T>(
                sql: procedureName,
                param: parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: commandTimeout,
                transaction: transaction
            );

            return result;
        }
        catch (Exception ex)
        {
            await TryLogDatabaseErrorAsync(connection, procedureName, parameters, ex);
            throw new InvalidOperationException($"{DatabaseErrorConstants.ProcedureErrorText} '{procedureName}': {ex.Message}", ex);
        }
    }

    public static async Task<(IEnumerable<TFirst> First, IEnumerable<TSecond> Second)> DapperProcQueryMultipleAsync<TFirst, TSecond>(
        this SqlConnection connection,
        string procedureName,
        object? parameters = null,
        int? commandTimeout = null,
        IDbTransaction? transaction = null)
    {
        try
        {
            using var multi = await connection.QueryMultipleAsync(
                sql: procedureName,
                param: parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: commandTimeout,
                transaction: transaction
            );

            if (multi.IsConsumed)
                return (Enumerable.Empty<TFirst>(), Enumerable.Empty<TSecond>());

            var first = await multi.ReadAsync<TFirst>();
            var second = multi.IsConsumed
                ? Enumerable.Empty<TSecond>()
                : await multi.ReadAsync<TSecond>();

            return (first, second);
        }
        catch (Exception ex)
        {
            await TryLogDatabaseErrorAsync(connection, procedureName, parameters, ex);
            throw new InvalidOperationException($"{DatabaseErrorConstants.ProcedureErrorText} '{procedureName}': {ex.Message}", ex);
        }
    }

    public static async Task<(IEnumerable<TFirst> First, IEnumerable<TSecond> Second, IEnumerable<TThird> Third)> DapperProcQueryTripleAsync<TFirst, TSecond, TThird>(
        this SqlConnection connection,
        string procedureName,
        object? parameters = null,
        int? commandTimeout = null,
        IDbTransaction? transaction = null)
    {
        try
        {
            using var multi = await connection.QueryMultipleAsync(
                sql: procedureName,
                param: parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: commandTimeout,
                transaction: transaction
            );

            if (multi.IsConsumed)
                return (Enumerable.Empty<TFirst>(), Enumerable.Empty<TSecond>(), Enumerable.Empty<TThird>());

            var first = await multi.ReadAsync<TFirst>();
            var second = multi.IsConsumed
                ? Enumerable.Empty<TSecond>()
                : await multi.ReadAsync<TSecond>();
            var third = multi.IsConsumed
                ? Enumerable.Empty<TThird>()
                : await multi.ReadAsync<TThird>();

            return (first, second, third);
        }
        catch (Exception ex)
        {
            await TryLogDatabaseErrorAsync(connection, procedureName, parameters, ex);
            throw new InvalidOperationException($"{DatabaseErrorConstants.ProcedureErrorText} '{procedureName}': {ex.Message}", ex);
        }
    }

    public static async Task<(IEnumerable<TFirst> First, IEnumerable<TSecond> Second, IEnumerable<TThird> Third, IEnumerable<TFourth> Fourth)> DapperProcQueryQuadrupleAsync<TFirst, TSecond, TThird, TFourth>(
        this SqlConnection connection,
        string procedureName,
        object? parameters = null,
        int? commandTimeout = null,
        IDbTransaction? transaction = null)
    {
        try
        {
            using var multi = await connection.QueryMultipleAsync(
                sql: procedureName,
                param: parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: commandTimeout,
                transaction: transaction
            );

            if (multi.IsConsumed)
                return (Enumerable.Empty<TFirst>(), Enumerable.Empty<TSecond>(), Enumerable.Empty<TThird>(), Enumerable.Empty<TFourth>());

            var first = await multi.ReadAsync<TFirst>();
            var second = multi.IsConsumed
                ? Enumerable.Empty<TSecond>()
                : await multi.ReadAsync<TSecond>();
            var third = multi.IsConsumed
                ? Enumerable.Empty<TThird>()
                : await multi.ReadAsync<TThird>();
            var fourth = multi.IsConsumed
                ? Enumerable.Empty<TFourth>()
                : await multi.ReadAsync<TFourth>();

            return (first, second, third, fourth);
        }
        catch (Exception ex)
        {
            await TryLogDatabaseErrorAsync(connection, procedureName, parameters, ex);
            throw new InvalidOperationException($"{DatabaseErrorConstants.ProcedureErrorText} '{procedureName}': {ex.Message}", ex);
        }
    }

    public static async Task<(
        IEnumerable<TFirst> First,
        IEnumerable<TSecond> Second,
        IEnumerable<TThird> Third,
        IEnumerable<TFourth> Fourth,
        IEnumerable<TFifth> Fifth)> DapperProcQueryQuintupleAsync<TFirst, TSecond, TThird, TFourth, TFifth>(
        this SqlConnection connection,
        string procedureName,
        object? parameters = null,
        int? commandTimeout = null,
        IDbTransaction? transaction = null)
    {
        try
        {
            using var multi = await connection.QueryMultipleAsync(
                sql: procedureName,
                param: parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: commandTimeout,
                transaction: transaction);

            if (multi.IsConsumed)
                return (
                    Enumerable.Empty<TFirst>(),
                    Enumerable.Empty<TSecond>(),
                    Enumerable.Empty<TThird>(),
                    Enumerable.Empty<TFourth>(),
                    Enumerable.Empty<TFifth>());

            var first = await multi.ReadAsync<TFirst>();
            var second = multi.IsConsumed ? Enumerable.Empty<TSecond>() : await multi.ReadAsync<TSecond>();
            var third = multi.IsConsumed ? Enumerable.Empty<TThird>() : await multi.ReadAsync<TThird>();
            var fourth = multi.IsConsumed ? Enumerable.Empty<TFourth>() : await multi.ReadAsync<TFourth>();
            var fifth = multi.IsConsumed ? Enumerable.Empty<TFifth>() : await multi.ReadAsync<TFifth>();

            return (first, second, third, fourth, fifth);
        }
        catch (Exception ex)
        {
            await TryLogDatabaseErrorAsync(connection, procedureName, parameters, ex);
            throw new InvalidOperationException($"{DatabaseErrorConstants.ProcedureErrorText} '{procedureName}': {ex.Message}", ex);
        }
    }

    public static async Task<(
        IEnumerable<TFirst> First,
        IEnumerable<TSecond> Second,
        IEnumerable<TThird> Third,
        IEnumerable<TFourth> Fourth,
        IEnumerable<TFifth> Fifth,
        IEnumerable<TSixth> Sixth)> DapperProcQuerySextupleAsync<TFirst, TSecond, TThird, TFourth, TFifth, TSixth>(
        this SqlConnection connection,
        string procedureName,
        object? parameters = null,
        int? commandTimeout = null,
        IDbTransaction? transaction = null)
    {
        try
        {
            using var multi = await connection.QueryMultipleAsync(
                sql: procedureName,
                param: parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: commandTimeout,
                transaction: transaction);

            if (multi.IsConsumed)
                return (
                    Enumerable.Empty<TFirst>(),
                    Enumerable.Empty<TSecond>(),
                    Enumerable.Empty<TThird>(),
                    Enumerable.Empty<TFourth>(),
                    Enumerable.Empty<TFifth>(),
                    Enumerable.Empty<TSixth>());

            var first = await multi.ReadAsync<TFirst>();
            var second = multi.IsConsumed ? Enumerable.Empty<TSecond>() : await multi.ReadAsync<TSecond>();
            var third = multi.IsConsumed ? Enumerable.Empty<TThird>() : await multi.ReadAsync<TThird>();
            var fourth = multi.IsConsumed ? Enumerable.Empty<TFourth>() : await multi.ReadAsync<TFourth>();
            var fifth = multi.IsConsumed ? Enumerable.Empty<TFifth>() : await multi.ReadAsync<TFifth>();
            var sixth = multi.IsConsumed ? Enumerable.Empty<TSixth>() : await multi.ReadAsync<TSixth>();

            return (first, second, third, fourth, fifth, sixth);
        }
        catch (Exception ex)
        {
            await TryLogDatabaseErrorAsync(connection, procedureName, parameters, ex);
            throw new InvalidOperationException($"{DatabaseErrorConstants.ProcedureErrorText} '{procedureName}': {ex.Message}", ex);
        }
    }

    public static async Task<(
        IEnumerable<TFirst> First,
        IEnumerable<TSecond> Second,
        IEnumerable<TThird> Third,
        IEnumerable<TFourth> Fourth,
        IEnumerable<TFifth> Fifth,
        IEnumerable<TSixth> Sixth,
        IEnumerable<TSeventh> Seventh)> DapperProcQuerySeptupleAsync<TFirst, TSecond, TThird, TFourth, TFifth, TSixth, TSeventh>(
        this SqlConnection connection,
        string procedureName,
        object? parameters = null,
        int? commandTimeout = null,
        IDbTransaction? transaction = null)
    {
        try
        {
            using var multi = await connection.QueryMultipleAsync(
                sql: procedureName,
                param: parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: commandTimeout,
                transaction: transaction);

            if (multi.IsConsumed)
                return (
                    Enumerable.Empty<TFirst>(),
                    Enumerable.Empty<TSecond>(),
                    Enumerable.Empty<TThird>(),
                    Enumerable.Empty<TFourth>(),
                    Enumerable.Empty<TFifth>(),
                    Enumerable.Empty<TSixth>(),
                    Enumerable.Empty<TSeventh>());

            var first = await multi.ReadAsync<TFirst>();
            var second = multi.IsConsumed ? Enumerable.Empty<TSecond>() : await multi.ReadAsync<TSecond>();
            var third = multi.IsConsumed ? Enumerable.Empty<TThird>() : await multi.ReadAsync<TThird>();
            var fourth = multi.IsConsumed ? Enumerable.Empty<TFourth>() : await multi.ReadAsync<TFourth>();
            var fifth = multi.IsConsumed ? Enumerable.Empty<TFifth>() : await multi.ReadAsync<TFifth>();
            var sixth = multi.IsConsumed ? Enumerable.Empty<TSixth>() : await multi.ReadAsync<TSixth>();
            var seventh = multi.IsConsumed ? Enumerable.Empty<TSeventh>() : await multi.ReadAsync<TSeventh>();

            return (first, second, third, fourth, fifth, sixth, seventh);
        }
        catch (Exception ex)
        {
            await TryLogDatabaseErrorAsync(connection, procedureName, parameters, ex);
            throw new InvalidOperationException($"{DatabaseErrorConstants.ProcedureErrorText} '{procedureName}': {ex.Message}", ex);
        }
    }

    public static async Task DapperProcExecuteAsync(
        this SqlConnection connection,
        string procedureName,
        object? parameters = null,
        int? commandTimeout = null,
        IDbTransaction? transaction = null)
    {
        try
        {
            var rowsAffected = await connection.ExecuteAsync(
                sql: procedureName,
                param: parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: commandTimeout,
                transaction: transaction
            );
        }
        catch (Exception ex)
        {
            await TryLogDatabaseErrorAsync(connection, procedureName, parameters, ex);
            throw new InvalidOperationException($"{DatabaseErrorConstants.ProcedureErrorText} '{procedureName}': {ex.Message}", ex);
        }
    }

    private static async Task TryLogDatabaseErrorAsync(SqlConnection connection, string procedureName, object? parameters, Exception exception)
    {
        if (procedureName.Equals("Logging.DatabaseErrorLog_Add", StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            await using var loggingConnection = new SqlConnection(_errorLogConnectionString ?? connection.ConnectionString);
            await loggingConnection.ExecuteAsync(
                sql: "Logging.DatabaseErrorLog_Add",
                param: new
                {
                    OrganizationId = ResolveOrganizationId(parameters),
                    OfficeId = ResolveOfficeId(parameters),
                    TableName = ResolveTableName(procedureName),
                    Message = TruncateMessage(exception.Message),
                    Exception = $"Stored procedure: {procedureName}{Environment.NewLine}{exception}"
                },
                commandType: CommandType.StoredProcedure
            );
            exception.Data[DatabaseErrorConstants.LoggedKey] = true;
        }
        catch
        {
            // Never mask the original error. It is not marked as logged, so ApplicationErrorLogger writes it to the Application Log.
        }
    }

    private static Guid? ResolveOrganizationId(object? parameters)
    {
        var rawValue = GetPropertyValue(parameters, "OrganizationId");
        if (rawValue is Guid guidValue)
            return guidValue;

        if (rawValue is string stringValue && Guid.TryParse(stringValue, out var parsedGuid))
            return parsedGuid;

        return null;
    }

    private static int? ResolveOfficeId(object? parameters)
    {
        var rawValue = GetPropertyValue(parameters, "OfficeId");
        if (rawValue is int intValue)
            return intValue;

        if (rawValue is string stringValue && int.TryParse(stringValue, out var parsedInt))
            return parsedInt;

        return null;
    }

    private static object? GetPropertyValue(object? target, string propertyName)
    {
        if (target == null)
            return null;

        var property = target.GetType().GetProperty(
            propertyName,
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

        return property?.GetValue(target);
    }

    private static string? ResolveTableName(string procedureName)
    {
        var dotIndex = procedureName.IndexOf('.');
        if (dotIndex < 0 || dotIndex == procedureName.Length - 1)
            return null;

        var objectName = procedureName[(dotIndex + 1)..];
        var underscoreIndex = objectName.IndexOf('_');
        return underscoreIndex > 0 ? objectName[..underscoreIndex] : objectName;
    }

    private static string TruncateMessage(string message)
    {
        const int maxLength = 2500;
        if (message.Length <= maxLength)
            return message;

        return message[..maxLength];
    }
}
