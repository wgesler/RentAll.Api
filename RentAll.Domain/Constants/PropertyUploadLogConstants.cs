namespace RentAll.Domain.Constants;

public static class PropertyUploadLogEvents
{
    public const string Property = "Property";
    public const string PropertyCreate = "PropertyCreate";
    public const string PropertyUpdate = "PropertyUpdate";
    public const string PhotoImport = "PhotoImport";
    public const string PhotoImportQueue = "PhotoImportQueue";
    public const string PhotoImportStatus = "PhotoImportStatus";
    public const string Photo = "Photo";
    public const string OwnerUpsert = "OwnerUpsert";
    public const string ContactUpsert = "ContactUpsert";
    public const string ReservationCreate = "ReservationCreate";
    public const string ReservationUpdate = "ReservationUpdate";
    public const string LeadCreate = "LeadCreate";
    public const string TicketCreate = "TicketCreate";
}

public static class PropertyUploadLogOperations
{
    public const string CreateProperty = "POST /property/external";
    public const string UpdateProperty = "PUT /property/external";
    public const string QueuePhotoImport = "POST|PUT /property/external (photos)";
    public const string GetPhotoImportStatus = "GET /property/external/{propertyCode}/photos/import/{importId}";
    public const string UpsertOwner = "POST /property/owners/external";
    public const string UpsertContact = "POST /contact/external";
    public const string CreateReservation = "POST /reservation/external";
    public const string CreateLead = "POST /leads/external";
    public const string CreateTicket = "POST /ticket/external";
}

public static class PropertyUploadLogStatuses
{
    public const string Success = "Success";
    public const string Failed = "Failed";
    public const string Partial = "Partial";
    public const string Pending = "Pending";
}
