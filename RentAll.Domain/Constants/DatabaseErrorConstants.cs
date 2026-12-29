namespace RentAll.Domain.Constants;

public static class DatabaseErrorConstants
{
    /// <summary>Starts the message of every failed stored procedure call. BaseController never sends a message containing this to the user.</summary>
    public const string ProcedureErrorText = "Error executing stored procedure";

    /// <summary>What the user sees instead. The UI adds "Please try again later, or contact your administrator."</summary>
    public const string UserMessage = "RentAll was unable to complete your request.";

    /// <summary>Exception.Data key set once the failure is in the Database Error Log. Without it, the failure goes to the Application Log.</summary>
    public const string LoggedKey = "RentAll.DatabaseErrorLogged";
}
