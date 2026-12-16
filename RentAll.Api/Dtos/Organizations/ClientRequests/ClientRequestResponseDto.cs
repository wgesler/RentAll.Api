using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Organizations.ClientRequests;

public class ClientRequestResponseDto
{
    public Guid ClientRequestId { get; set; }
    public int ClientRequestStatusId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public int OrganizationTypeId { get; set; }
    public string Address1 { get; set; } = string.Empty;
    public string? Address2 { get; set; }
    public string? Suite { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public bool IsInternational { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Fax { get; set; }
    public string ContactFirstName { get; set; } = string.Empty;
    public string ContactLastName { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string Website { get; set; } = string.Empty;
    public int PropertyCount { get; set; }
    public int OfficeCount { get; set; }
    public Guid? OrganizationId { get; set; }
    public List<int> FeatureTypeIds { get; set; } = new();
    public bool HasLogo { get; set; }
    public FileDetails? Logo { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }

    public ClientRequestResponseDto(ClientRequest clientRequest)
    {
        ClientRequestId = clientRequest.ClientRequestId;
        ClientRequestStatusId = (int)clientRequest.ClientRequestStatus;
        Name = clientRequest.Name;
        DisplayName = clientRequest.DisplayName;
        OrganizationTypeId = (int)clientRequest.OrganizationType;
        Address1 = clientRequest.Address1;
        Address2 = clientRequest.Address2;
        Suite = clientRequest.Suite;
        City = clientRequest.City;
        State = clientRequest.State;
        Zip = clientRequest.Zip;
        IsInternational = clientRequest.IsInternational;
        Phone = clientRequest.Phone;
        Fax = clientRequest.Fax;
        ContactFirstName = clientRequest.ContactFirstName;
        ContactLastName = clientRequest.ContactLastName;
        ContactEmail = clientRequest.ContactEmail;
        ContactPhone = clientRequest.ContactPhone;
        Website = clientRequest.Website;
        PropertyCount = clientRequest.PropertyCount;
        OfficeCount = clientRequest.OfficeCount;
        OrganizationId = clientRequest.OrganizationId;
        FeatureTypeIds = clientRequest.FeatureTypes.Select(featureType => (int)featureType).ToList();
        HasLogo = !string.IsNullOrWhiteSpace(clientRequest.LogoPath);
        CreatedOn = clientRequest.CreatedOn;
        ModifiedOn = clientRequest.ModifiedOn;
    }
}
