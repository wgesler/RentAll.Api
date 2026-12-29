namespace RentAll.Api.Dtos.Properties.Properties;

public class UpsertPropertySelectionDto
{
    public Guid UserId { get; set; }
    public int FromUnitLevel { get; set; }
    public int ToUnitLevel { get; set; }
    public int FromBeds { get; set; }
    public int ToBeds { get; set; }
    public int Accommodates { get; set; }
    public decimal MaxRent { get; set; }
    public string? PropertyCode { get; set; }
    public int PropertyLeaseTypeId { get; set; }
    public int PropertyTypeId { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public bool Cable { get; set; }
    public bool Streaming { get; set; }
    public bool Pool { get; set; }
    public bool Jacuzzi { get; set; }
    public bool Security { get; set; }
    public bool Parking { get; set; }
    public bool Pets { get; set; }
    public bool DogsOkay { get; set; }
    public bool CatsOkay { get; set; }
    public bool Smoking { get; set; }
    public bool HighSpeedInternet { get; set; }
    public int PropertyStatusId { get; set; }
    public string? OfficeCode { get; set; }
    public List<string> BuildingCodes { get; set; } = new List<string>();
    public List<string> RegionCodes { get; set; } = new List<string>();
    public List<string> AreaCodes { get; set; } = new List<string>();

    public (bool IsValid, string? ErrorMessage) IsValid(Guid currentUser)
    {
        if (UserId == Guid.Empty || UserId != currentUser)
            return (false, "Please select a valid user.");

        if (FromUnitLevel < 0)
            return (false, "From unit level must be zero or greater.");

        if (ToUnitLevel < 0)
            return (false, "To unit level must be zero or greater.");

        if (ToUnitLevel < FromUnitLevel)
            return (false, "To unit level must be greater than or equal to the from unit level.");

        if (FromBeds < 0)
            return (false, "From beds must be zero or greater.");

        if (ToBeds < 0)
            return (false, "To beds must be zero or greater.");

        if (ToBeds < FromBeds)
            return (false, "To beds must be greater than or equal to the from beds.");

        if (Accommodates < 0)
            return (false, "Accommodates must be zero or greater.");

        if (MaxRent < 0)
            return (false, "Maximum rent must be zero or greater.");

        return (true, null);
    }

    public PropertySelection ToModel()
    {
        return new PropertySelection
        {
            UserId = UserId,
            FromUnitLevel = FromUnitLevel,
            ToUnitLevel = ToUnitLevel,
            FromBeds = FromBeds,
            ToBeds = ToBeds,
            Accommodates = Accommodates,
            MaxRent = MaxRent,
            PropertyCode = PropertyCode,
            PropertyLeaseTypeId = PropertyLeaseTypeId,
            PropertyTypeId = PropertyTypeId,
            City = City,
            State = State,
            Cable = Cable,
            Streaming = Streaming,
            Pool = Pool,
            Jacuzzi = Jacuzzi,
            Security = Security,
            Parking = Parking,
            Pets = Pets,
            DogsOkay = DogsOkay,
            CatsOkay = CatsOkay,
            Smoking = Smoking,
            HighSpeedInternet = HighSpeedInternet,
            PropertyStatusId = PropertyStatusId,
            OfficeCode = OfficeCode,
            BuildingCodes = BuildingCodes ?? new List<string>(),
            RegionCodes = RegionCodes ?? new List<string>(),
            AreaCodes = AreaCodes ?? new List<string>()
        };
    }
}
