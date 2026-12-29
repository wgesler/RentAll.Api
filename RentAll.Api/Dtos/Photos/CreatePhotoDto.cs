using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Photos;

public class CreatePhotoDto
{
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public Guid MaintenanceId { get; set; }
    public FileDetails FileDetails { get; set; } = new FileDetails();

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (MaintenanceId == Guid.Empty)
            return (false, "Maintenance record is required.");

        if (FileDetails == null || string.IsNullOrWhiteSpace(FileDetails.File))
            return (false, "File is required.");

        if (string.IsNullOrWhiteSpace(FileDetails.FileName))
            return (false, "File name is required.");

        if (string.IsNullOrWhiteSpace(FileDetails.ContentType))
            return (false, "Content type is required.");

        return (true, null);
    }

    public Photo ToModel(Guid organizationId, Guid currentUser)
    {
        return new Photo
        {
            OrganizationId = organizationId,
            OfficeId = OfficeId,
            MaintenanceId = MaintenanceId,
            FileName = Path.GetFileNameWithoutExtension(FileDetails.FileName),
            FileExtension = Path.GetExtension(FileDetails.FileName),
            ContentType = FileDetails.ContentType,
            PhotoPath = null, // Will be set by controller after file save
            CreatedBy = currentUser
        };
    }
}
