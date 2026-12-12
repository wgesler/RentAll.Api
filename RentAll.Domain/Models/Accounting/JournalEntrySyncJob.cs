namespace RentAll.Domain.Models;

/// <summary>
/// A running (or recently finished) background journal-entry job, kept in memory. Lock SyncRoot to read or change it.
/// </summary>
public class JournalEntrySyncJob
{
    public required string JobId { get; init; }
    public bool IsRunning { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public string? Message { get; set; }
    public Dictionary<string, JournalEntrySyncTypeStatus> Types { get; } = new(StringComparer.OrdinalIgnoreCase);
    public object SyncRoot { get; } = new();
}

/// <summary>
/// A point-in-time copy of a job, safe to hand back to the caller.
/// </summary>
public class JournalEntrySyncJobStatus
{
    public string JobId { get; set; } = string.Empty;
    public bool IsRunning { get; set; }
    public bool IsCompleted { get; set; }
    public string? Message { get; set; }
    public List<JournalEntrySyncTypeStatus> Types { get; set; } = [];
}

public class JournalEntrySyncTypeStatus
{
    public string Type { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Processed { get; set; }
    public int Skipped { get; set; }
    public int Errors { get; set; }
    public List<string> ErrorMessages { get; set; } = [];
    public string Status { get; set; } = "Pending";
}
