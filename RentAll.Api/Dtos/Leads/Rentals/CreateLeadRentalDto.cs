using RentAll.Domain.Models.Leads;

namespace RentAll.Api.Dtos.Leads.Rentals;

public class CreateLeadRentalDto
{
    public Guid OrganizationId { get; set; }
    public int LeadStateId { get; set; }
    public int OfficeId { get; set; }
    public Guid? AgentId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? DesiredLocation { get; set; }
    public string? PropertyRefId { get; set; }
    public string? EstimatedArrivalDate { get; set; }
    public string? EstimatedDepartureDate { get; set; }
    public decimal? MaxMonthlyBudget { get; set; }
    public int? MinBedrooms { get; set; }
    public string? NumberOfOccupants { get; set; }
    public string? WhatBringsYouToTown { get; set; }
    public string? HowDidYouFindUs { get; set; }
    public string? TellUsMoreAboutHowYouFoundUs { get; set; }
    public bool? PetFriendly { get; set; }
    public DateOnly? DecisionDate { get; set; }
    public string? OrganizationName { get; set; }
    public string? AdditionalInformation { get; set; }
    public string? Notes { get; set; }
    public string? QuotePath { get; set; }
    public bool INeedAsap { get; set; }
    public bool EmailPhoneConsent { get; set; }
    public bool SmsConsent { get; set; }
    public bool IsActive { get; set; }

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

        if (AgentId.HasValue && AgentId.Value == Guid.Empty)
            return (false, "Please select a valid agent.");

        if (!string.IsNullOrWhiteSpace(Email) && !LeadDtoValidation.IsValidEmail(Email))
            return (false, "Please enter a valid email address.");

        if (MaxMonthlyBudget.HasValue && MaxMonthlyBudget.Value < 0)
            return (false, "Maximum monthly budget cannot be negative.");

        if (MinBedrooms.HasValue && MinBedrooms.Value < 0)
            return (false, "Minimum bedrooms cannot be negative.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (!string.IsNullOrWhiteSpace(currentOffices)
            && !currentOffices.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == OfficeId))
            return (false, "You do not have access to this office. Please contact your administrator.");

        return (true, null);
    }

    public LeadRental ToModel(Guid organizationId, Guid currentUser) =>
        new()
        {
            OrganizationId = organizationId,
            OfficeId = OfficeId,
            LeadState = (LeadStateType)LeadStateId,
            AgentId = AgentId,
            FirstName = FirstName,
            LastName = LastName,
            Email = Email,
            Phone = Phone,
            DesiredLocation = DesiredLocation,
            PropertyRefId = PropertyRefId,
            EstimatedArrivalDate = EstimatedArrivalDate,
            EstimatedDepartureDate = EstimatedDepartureDate,
            MaxMonthlyBudget = MaxMonthlyBudget,
            MinBedrooms = MinBedrooms,
            NumberOfOccupants = NumberOfOccupants,
            WhatBringsYouToTown = WhatBringsYouToTown,
            HowDidYouFindUs = HowDidYouFindUs,
            TellUsMoreAboutHowYouFoundUs = TellUsMoreAboutHowYouFoundUs,
            PetFriendly = PetFriendly,
            DecisionDate = DecisionDate,
            OrganizationName = OrganizationName,
            AdditionalInformation = AdditionalInformation,
            Notes = Notes,
            CreatedBy = currentUser,
            ModifiedBy = currentUser,
            QuotePath = QuotePath,
            INeedAsap = INeedAsap,
            EmailPhoneConsent = EmailPhoneConsent,
            SmsConsent = SmsConsent,
            IsActive = IsActive
        };

}
