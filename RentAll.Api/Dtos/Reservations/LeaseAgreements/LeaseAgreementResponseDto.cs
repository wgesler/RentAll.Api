using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Reservations.LeaseAgreements;

public class LeaseAgreementResponseDto
{
    public Guid ReservationId { get; set; }
    public string? LeaseAgreementPath { get; set; }
    public FileDetails? LeaseAgreementFileDetails { get; set; }
}
