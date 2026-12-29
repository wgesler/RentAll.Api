namespace RentAll.Api.Dtos.Organizations.Colors;

public class UpdateColorDto
{
    public int ColorId { get; set; }
    public Guid OrganizationId { get; set; }
    public int ReservationStatusId { get; set; }
    public int? NoticeDays { get; set; }
    public string Color { get; set; } = string.Empty;

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (ColorId < 0)
            return (false, "Color is required.");

        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (ReservationStatusId < 0)
            return (false, "Reservation status is required.");

        if (!Enum.IsDefined(typeof(ReservationStatus), ReservationStatusId))
            return (false, "Please select a valid reservation status.");

        if (NoticeDays.HasValue && NoticeDays.Value <= 0)
            return (false, "Notice days must be greater than zero.");

        if (string.IsNullOrWhiteSpace(Color))
            return (false, "Color value is required.");

        // Remove # prefix if present for validation
        var colorValue = Color.TrimStart('#');

        // Validate Color format (should be 6 hex characters)
        if (colorValue.Length != 6 || !System.Text.RegularExpressions.Regex.IsMatch(colorValue, @"^[0-9A-Fa-f]{6}$"))
            return (false, "Color must be a 6-character hexadecimal value (e.g., FF0000 or #FF0000).");

        return (true, null);
    }

    public Colour ToModel()
    {
        return new Colour
        {
            ColorId = ColorId,
            OrganizationId = OrganizationId,
            ReservationStatusId = ReservationStatusId,
            NoticeDays = NoticeDays,
            Color = Color
        };
    }
}
