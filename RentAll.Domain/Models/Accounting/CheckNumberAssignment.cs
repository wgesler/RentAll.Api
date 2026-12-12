namespace RentAll.Domain.Models;

/// <summary>
/// One check number given to a journal entry when checks are printed.
/// </summary>
public sealed record CheckNumberAssignment(Guid JournalEntryId, string CheckNumber);

/// <summary>
/// Result of assigning check numbers. ErrorMessage is set when it stopped; IsNotFound says whether that was a missing office or bank.
/// </summary>
public sealed class CheckNumberAssignmentResult
{
    public List<CheckNumberAssignment> Assignments { get; set; } = new();
    public int NextCheckNumber { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsNotFound { get; set; }

    public static CheckNumberAssignmentResult NotFound(string message) => new() { ErrorMessage = message, IsNotFound = true };
    public static CheckNumberAssignmentResult Invalid(string message) => new() { ErrorMessage = message };
}
