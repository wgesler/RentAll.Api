namespace RentAll.Domain.Configuration
{
    public class AppSettings
    {
        public string? PublicApiBaseUrl { get; set; }
        /// <summary>The RentAll web app address, used in emailed links (password reset).</summary>
        public string? PublicAppBaseUrl { get; set; }
        public string[] AllowedHostNames { get; set; } = Array.Empty<string>();
        public string Environment { get; set; } = string.Empty;
        public string Container { get; set; } = string.Empty;
        public List<DbConnection> DbConnections { get; set; } = new List<DbConnection>();
        public List<EmailRecipient> EmailRecipients { get; set; } = new List<EmailRecipient>();
        public List<ServiceConnection> ServiceConnections { get; set; } = new List<ServiceConnection>();

        /// <summary>The DbConnections key for the RentAll database. A fixed name, not the database name (staging's database is RentAllStage, its key is still RentAll).</summary>
        public const string RentAllDbName = "RentAll";

        /// <summary>
        /// The RentAll database connection string: the DbConnections entry named RentAll. Every repository and the database health check use this,
        /// so a wrong or missing setting stops startup with a message naming the setting instead of failing later with a NullReferenceException.
        /// </summary>
        public string GetRentAllConnectionString()
        {
            var connection = DbConnections.Find(o => string.Equals(o.DbName?.Trim(), RentAllDbName, StringComparison.OrdinalIgnoreCase));
            if (connection == null)
                throw new InvalidOperationException($"AppSettings:DbConnections has no entry with DbName '{RentAllDbName}'. DbName is a fixed key, not the database name: leave it RentAll (from appsettings.json) and set only AppSettings__DbConnections__0__ConnectionString.");
            if (string.IsNullOrWhiteSpace(connection.ConnectionString))
                throw new InvalidOperationException($"The AppSettings:DbConnections entry '{RentAllDbName}' has no ConnectionString. Set AppSettings__DbConnections__0__ConnectionString (User Secrets locally).");
            return connection.ConnectionString;
        }
    }

    public class DbConnection
    {
        public string DbName { get; set; } = string.Empty;
        public string ConnectionString { get; set; } = string.Empty;
    }

    public class EmailRecipient
    {
        public string Name { get; set; } = string.Empty;
        public string EmailAddress { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string ReplyTo { get; set; } = string.Empty;
    }

    public class ServiceConnection
    {
        public string ServiceName { get; set; } = string.Empty;
        public string ServiceURL { get; set; } = string.Empty;
    }
}
