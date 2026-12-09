namespace RentAll.Api.Dtos.Common;

public class UpdateFeatureFlagsRequestDto
{
    public bool? Accounting { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        return (true, null);
    }
}
