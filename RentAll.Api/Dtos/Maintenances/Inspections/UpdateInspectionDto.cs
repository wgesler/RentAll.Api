namespace RentAll.Api.Dtos.Maintenances.Inspections;

public class UpdateInspectionDto
{
    public int InspectionId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public Guid PropertyId { get; set; }
    public Guid? ReservationId { get; set; }
    public string? ReservationCode { get; set; }
    public int InspectionTypeId { get; set; }
    public string? InspectionCheckList { get; set; }
    public string? DocumentPath { get; set; }
    public bool IsActive { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (InspectionId <= 0)
            return (false, "Inspection is required.");

        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (PropertyId == Guid.Empty)
            return (false, "Property is required.");

        if (!Enum.IsDefined(typeof(InspectionType), InspectionTypeId))
            return (false, "Please select a valid inspection type.");

        return (true, null);
    }

    public Inspection ToModel(Guid currentUser)
    {
        return new Inspection
        {
            InspectionId = InspectionId,
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            PropertyId = PropertyId,
            ReservationId = ReservationId,
            ReservationCode = ReservationCode,
            InspectionType = (InspectionType)InspectionTypeId,
            InspectionCheckList = InspectionCheckList,
            DocumentPath = DocumentPath,
            IsActive = IsActive,
            ModifiedBy = currentUser
        };
    }
}
