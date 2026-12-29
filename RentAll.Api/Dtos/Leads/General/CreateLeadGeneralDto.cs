using RentAll.Domain.Models.Leads;

namespace RentAll.Api.Dtos.Leads.General;

public class CreateLeadGeneralDto
{
    public Guid OrganizationId { get; set; }
    public int LeadStateId { get; set; }
    public int OfficeId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;

    public (bool IsValid, string? ErrorMessage) IsValid(string? currentOffices)
    {
        if (currentOffices == null && OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (!Enum.IsDefined(typeof(LeadStateType), LeadStateId))
            return (false, "Please select a valid lead status.");

        if (string.IsNullOrWhiteSpace(FirstName))
            return (false, "First name is required.");

        if (string.IsNullOrWhiteSpace(LastName))
            return (false, "Last name is required.");

        if (string.IsNullOrWhiteSpace(Email))
            return (false, "Email is required.");

        if (!LeadDtoValidation.IsValidEmail(Email))
            return (false, "Please enter a valid email address.");

        if (string.IsNullOrWhiteSpace(Phone))
            return (false, "Phone is required.");

        if (string.IsNullOrWhiteSpace(Message))
            return (false, "Message is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (!string.IsNullOrWhiteSpace(currentOffices)
            && !currentOffices.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == OfficeId))
            return (false, "You do not have access to this office. Please contact your administrator.");

        return (true, null);
    }

    public LeadGeneral ToModel(Guid organizationId, Guid currentUser) =>
        new()
        {
            OrganizationId = organizationId,
            OfficeId = OfficeId,
            LeadState = (LeadStateType)LeadStateId,
            FirstName = FirstName?.Trim(),
            LastName = LastName?.Trim(),
            Email = Email?.Trim(),
            PhoneMobile = Phone?.Trim(),
            Message = Message?.Trim(),
            Notes = Notes?.Trim(),
            CreatedBy = currentUser,
            ModifiedBy = currentUser,
            IsActive = IsActive
        };
}
