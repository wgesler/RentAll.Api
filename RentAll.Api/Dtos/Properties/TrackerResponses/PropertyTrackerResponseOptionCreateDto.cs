namespace RentAll.Api.Dtos.Properties.TrackerResponses;

public class PropertyTrackerResponseOptionCreateDto
{
    public Guid TrackerResponseId { get; set; }
    public Guid TrackerDefinitionOptionId { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (TrackerResponseId == Guid.Empty)
            return (false, "Tracker response is required.");

        if (TrackerDefinitionOptionId == Guid.Empty)
            return (false, "Tracker option is required.");

        return (true, null);
    }

    public TrackerResponseOption ToModel(Guid currentUser)
    {
        return new TrackerResponseOption
        {
            TrackerResponseId = TrackerResponseId,
            TrackerDefinitionOptionId = TrackerDefinitionOptionId,
            CreatedBy = currentUser
        };
    }
}
