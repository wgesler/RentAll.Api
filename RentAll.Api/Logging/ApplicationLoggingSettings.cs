namespace RentAll.Api.Logging;

public class ApplicationLoggingSettings
{
    public bool Enabled { get; set; } = true;
    public LogLevel MinimumLevel { get; set; } = LogLevel.Error;
    public int QueueCapacity { get; set; } = 2000;
    public bool RetentionEnabled { get; set; } = true;
    public int RetentionDays { get; set; } = 30;
    // API calls that take longer than this many seconds are written to the Application Log. 0 turns it off.
    public int SlowRequestSeconds { get; set; } = 3;
}
