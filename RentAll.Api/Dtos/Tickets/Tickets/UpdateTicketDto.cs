using RentAll.Api.Dtos.Tickets.TicketNotes;

namespace RentAll.Api.Dtos.Tickets.Tickets;

public class UpdateTicketDto
{
    public Guid TicketId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public Guid? PropertyId { get; set; }
    public Guid? ReservationId { get; set; }
    public Guid? AssigneeId { get; set; }
    public Guid? AgentId { get; set; }
    public string TicketCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? StepsToReproduce { get; set; }
    public int TicketStateTypeId { get; set; }
    public bool NeedPermissionToEnter { get; set; }
    public bool PermissionGranted { get; set; }
    public bool OwnerContacted { get; set; }
    public bool ConfirmedWithTenant { get; set; }
    public bool FollowedUpWithOwner { get; set; }
    public bool WorkOrderCompleted { get; set; }
    public bool IsForRentAll { get; set; }
    public List<UpdateTicketNoteDto>? Notes { get; set; } = new List<UpdateTicketNoteDto>();
    public bool IsActive { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (TicketId == Guid.Empty)
            return (false, "Ticket is required.");

        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (string.IsNullOrWhiteSpace(TicketCode))
            return (false, "Ticket number is required.");

        if (string.IsNullOrWhiteSpace(Title))
            return (false, "Title is required.");

        if (string.IsNullOrWhiteSpace(Description))
            return (false, "Description is required.");

        if (!Enum.IsDefined(typeof(TicketStateType), TicketStateTypeId))
            return (false, "Please select a valid ticket status.");

        if (Notes != null)
        {
            foreach (var note in Notes.Where(n => n != null && !string.IsNullOrWhiteSpace(n.Note)))
            {
                var (isValid, errorMessage) = note.IsValid();
                if (!isValid)
                    return (false, $"Please correct the ticket notes. {errorMessage}");
            }
        }

        return (true, null);
    }

    public Ticket ToModel(Guid currentUser)
    {
        return new Ticket
        {
            TicketId = TicketId,
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            PropertyId = PropertyId,
            ReservationId = ReservationId,
            AssigneeId = AssigneeId,
            AgentId = AgentId,
            TicketCode = TicketCode,
            Title = Title,
            Description = Description,
            StepsToReproduce = IsForRentAll ? StepsToReproduce : null,
            TicketStateType = (TicketStateType)TicketStateTypeId,
            NeedPermissionToEnter = NeedPermissionToEnter,
            PermissionGranted = PermissionGranted,
            OwnerContacted = OwnerContacted,
            ConfirmedWithTenant = ConfirmedWithTenant,
            FollowedUpWithOwner = FollowedUpWithOwner,
            WorkOrderCompleted = WorkOrderCompleted,
            IsForRentAll = IsForRentAll,
            Notes = Notes?
                .Where(note => note != null && !string.IsNullOrWhiteSpace(note.Note))
                .Select(note => note.ToModel(currentUser))
                .ToList() ?? new List<TicketNote>(),
            IsActive = IsActive,
            ModifiedBy = currentUser
        };
    }
}
