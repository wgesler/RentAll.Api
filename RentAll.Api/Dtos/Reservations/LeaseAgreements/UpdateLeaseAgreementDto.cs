using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Reservations.LeaseAgreements;

public class UpdateLeaseAgreementDto
{
    public string? LeaseAgreementPath { get; set; }
    public FileDetails? LeaseAgreementFileDetails { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        return (true, null);
    }
}
