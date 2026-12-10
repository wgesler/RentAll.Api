namespace RentAll.Infrastructure.Entities.Logging;

public class NumberMessageLogEntity
{
    public int Id { get; set; }
    public Guid OrganizationId { get; set; }
    public int? OfficeId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public int? StatusCode { get; set; }
    public int? ElapsedMs { get; set; }
    public string? Request { get; set; }
    public string? Response { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
}
