using RentAll.Domain.Models.Leads;

namespace RentAll.Api.Dtos.Leads.General;

public class UpdateLeadGeneralDto
{
    public int GeneralId { get; set; }
    public int OfficeId { get; set; }
    public int LeadStateId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public bool IsActive { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid(string? currentOffices)
    {
        if (GeneralId <= 0)
            return (false, "General lead is required.");

        if (!Enum.IsDefined(typeof(LeadStateType), LeadStateId))
            return (false, "Please select a valid lead status.");

        if (string.IsNullOrWhiteSpace(FirstName))
            return (false, "First name is required.");

        if (string.IsNullOrWhiteSpace(LastName))
            return (false, "Last name is required.");

        if (string.IsNullOrWhiteSpace(Email))
            return (false, "Email is required.");

        if (!string.IsNullOrWhiteSpace(Email) && !LeadDtoValidation.IsValidEmail(Email))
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
            GeneralId = GeneralId,
            OrganizationId = organizationId,
            OfficeId = OfficeId,
            LeadState = (LeadStateType)LeadStateId,
            FirstName = FirstName?.Trim(),
            LastName = LastName?.Trim(),
            Email = Email?.Trim(),
            PhoneMobile = Phone?.Trim(),
            Message = Message?.Trim(),
            Notes = Notes?.Trim(),
            ModifiedBy = currentUser,
            IsActive = IsActive
        };
}
