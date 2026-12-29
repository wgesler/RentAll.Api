namespace RentAll.Api.Dtos.Maintenances.Maintenances;

public class UpdateMaintenanceDto
{
    public Guid MaintenanceId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public Guid PropertyId { get; set; }
    public string InspectionCheckList { get; set; } = string.Empty;
    public Guid? CleanerUserId { get; set; }
    public DateOnly? CleaningDate { get; set; }
    public Guid? InspectorUserId { get; set; }
    public DateOnly? InspectingDate { get; set; }
    public Guid? CarpetUserId { get; set; }
    public DateOnly? CarpetDate { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (MaintenanceId == Guid.Empty)
            return (false, "Maintenance record is required.");

        if (PropertyId == Guid.Empty)
            return (false, "Property is required.");

        if (string.IsNullOrWhiteSpace(InspectionCheckList))
            return (false, "Inspection checklist is required.");

        if (!string.IsNullOrWhiteSpace(Notes) && Notes.Length > 500)
            return (false, "Notes must be 500 characters or fewer.");

        return (true, null);
    }

    public Maintenance ToModel(Guid currentUser)
    {
        return new Maintenance
        {
            MaintenanceId = MaintenanceId,
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            PropertyId = PropertyId,
            InspectionCheckList = InspectionCheckList,
            CleanerUserId = CleanerUserId,
            CleaningDate = CleaningDate,
            InspectorUserId = InspectorUserId,
            InspectingDate = InspectingDate,
            CarpetUserId = CarpetUserId,
            CarpetDate = CarpetDate,
            Notes = Notes,
            IsActive = IsActive,
            IsDeleted = IsDeleted,
            ModifiedBy = currentUser
        };
    }
}
