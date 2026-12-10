namespace RentAll.Api.Dtos.Logs;

public class NumberMessageLogResponseDto
{
    public int Id { get; set; }
    public Guid? OrganizationId { get; set; }
    public int? OfficeId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public int? StatusCode { get; set; }
    public int? ElapsedMs { get; set; }
    public string? Request { get; set; }
    public string? Response { get; set; }
    public DateTimeOffset CreatedOn { get; set; }

    public NumberMessageLogResponseDto(NumberMessageLog numberMessageLog)
    {
        Id = numberMessageLog.Id;
        OrganizationId = numberMessageLog.OrganizationId;
        OfficeId = numberMessageLog.OfficeId;
        Action = numberMessageLog.Action;
        Method = numberMessageLog.Method;
        Url = numberMessageLog.Url;
        StatusCode = numberMessageLog.StatusCode;
        ElapsedMs = numberMessageLog.ElapsedMs;
        Request = numberMessageLog.Request;
        Response = numberMessageLog.Response;
        CreatedOn = numberMessageLog.CreatedOn;
    }
}
