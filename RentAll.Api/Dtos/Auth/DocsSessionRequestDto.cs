namespace RentAll.Api.Dtos.Auth;

/// <summary>The User Guide topic to open, for example "welcome" or "accounting/bank/deposits".</summary>
public class DocsSessionRequestDto
{
    public string? Topic { get; set; }
}
