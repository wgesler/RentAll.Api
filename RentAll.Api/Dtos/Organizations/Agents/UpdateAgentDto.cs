namespace RentAll.Api.Dtos.Organizations.Agents;

public class UpdateAgentDto
{
    public Guid AgentId { get; set; }
    public Guid OrganizationId { get; set; }
    public int? OfficeId { get; set; }
    public List<int> Offices { get; set; } = new List<int>();
    public string AgentCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (AgentId == Guid.Empty)
            return (false, "Agent is required.");

        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (string.IsNullOrWhiteSpace(AgentCode))
            return (false, "Agent Code is required.");

        if (AgentCode.Length > 10)
            return (false, "Agent Code must be 10 characters or fewer.");

        if (string.IsNullOrWhiteSpace(Name))
            return (false, "Name is required.");

        if ((Offices == null || !Offices.Any(id => id > 0)) && (!OfficeId.HasValue || OfficeId.Value <= 0))
            return (false, "Please select at least one office.");

        return (true, null);
    }

    public Agent ToModel(Guid currentUser)
    {
        return new Agent
        {
            AgentId = AgentId,
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            Offices = AgentOfficeDtoExtensions.ResolveOffices(OfficeId, Offices),
            AgentCode = AgentCode,
            Name = Name,
            IsActive = IsActive,
            ModifiedBy = currentUser
        };
    }
}
