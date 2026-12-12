using RentAll.Domain.Enums;

namespace RentAll.Domain.Managers;

public partial class MaintenanceManager
{
    #region Receipt Files
    /// <summary>
    /// Matches a stored file to a receipt (admin receipt matching): moves the file into the receipt's office folder named by
    /// the receipt code, saves the new path on the receipt, then deletes the receipt's previous file if it had a different one.
    /// </summary>
    public async Task<(ReceiptFileMatchStatus Status, string? ReceiptPath)> MatchReceiptFileAsync(Guid organizationId, Guid receiptId, string sourcePath)
    {
        var receipt = await _maintenanceRepository.GetReceiptByIdAsync(receiptId, organizationId);
        if (receipt == null)
            return (ReceiptFileMatchStatus.ReceiptNotFound, null);

        var office = await _organizationRepository.GetOfficeByIdAsync(receipt.OfficeId, organizationId);
        var moved = await _fileService.RelocateStoredImageAsync(sourcePath.Trim(), organizationId, office?.Name, "receipts", receipt.ReceiptCode, 2048);
        if (moved.Missing || string.IsNullOrWhiteSpace(moved.NewPath))
            return (ReceiptFileMatchStatus.FileNotFound, null);

        var previousPath = receipt.ReceiptPath;
        var updated = await _adminStorageRepository.UpdateReceiptPathAsync(receipt.ReceiptId, organizationId, moved.NewPath);
        if (updated < 1)
            return (ReceiptFileMatchStatus.PathNotSaved, null);

        if (!string.IsNullOrWhiteSpace(previousPath)
            && !string.Equals(previousPath, moved.NewPath, StringComparison.OrdinalIgnoreCase))
        {
            await _fileService.DeleteStoredFileAsync(previousPath);
        }

        return (ReceiptFileMatchStatus.Matched, moved.NewPath);
    }
    #endregion
}
