using RentAll.Domain.Models;

namespace RentAll.Api.Dtos.Accounting.JournalEntries;

public class JournalEntrySyncJobStatusDto
{
    public JournalEntrySyncJobStatusDto()
    {
    }

    public JournalEntrySyncJobStatusDto(JournalEntrySyncJobStatus status)
    {
        JobId = status.JobId;
        IsRunning = status.IsRunning;
        IsCompleted = status.IsCompleted;
        Message = status.Message;
        Types = status.Types.Select(type => new JournalEntrySyncJobTypeStatusDto(type)).ToList();
    }

    public string JobId { get; set; } = string.Empty;
    public bool IsRunning { get; set; }
    public bool IsCompleted { get; set; }
    public string? Message { get; set; }
    public List<JournalEntrySyncJobTypeStatusDto> Types { get; set; } = [];
}

public class JournalEntrySyncJobTypeStatusDto
{
    public JournalEntrySyncJobTypeStatusDto()
    {
    }

    public JournalEntrySyncJobTypeStatusDto(JournalEntrySyncTypeStatus status)
    {
        Type = status.Type;
        Label = status.Label;
        Total = status.Total;
        Processed = status.Processed;
        Skipped = status.Skipped;
        Errors = status.Errors;
        ErrorMessages = status.ErrorMessages.ToList();
        Status = status.Status;
    }

    public string Type { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Processed { get; set; }
    public int Skipped { get; set; }
    public int Errors { get; set; }
    public List<string> ErrorMessages { get; set; } = [];
    public string Status { get; set; } = "Pending";
}
