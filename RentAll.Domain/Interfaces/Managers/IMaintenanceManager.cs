using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Managers;

public interface IMaintenanceManager
{
    Task<Maintenance> UpdateByIdAsync(Maintenance maintenanceRecord, string officeAccess);
    Task<bool> CurrentInspectionAlreadyExistsForProperty(Guid propertyId, Guid organizationId, string officeAccess);
    Task<(ReceiptFileMatchStatus Status, string? ReceiptPath)> MatchReceiptFileAsync(Guid organizationId, Guid receiptId, string sourcePath);
}
