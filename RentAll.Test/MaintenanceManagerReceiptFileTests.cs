using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Common;

namespace RentAll.Test;

/// <summary>
/// MaintenanceManager.MatchReceiptFileAsync (admin receipt matching), moved out of AdminReceiptsController.
/// </summary>
public class MaintenanceManagerReceiptFileTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid ReceiptId = Guid.NewGuid();
    private const string NewPath = "org/Denver/receipts/RC-000000001.jpg";

    private readonly Mock<IMaintenanceRepository> _maintenanceRepository = new();
    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IAdminStorageRepository> _adminStorageRepository = new();
    private readonly Mock<IFileService> _fileService = new();

    [Fact]
    public async Task MovesFileSavesPathAndDeletesOldFile()
    {
        SetupReceipt("org/Denver/receipts/old.jpg");
        SetupMove(new StoredImageRelocation { NewPath = NewPath });
        _adminStorageRepository.Setup(r => r.UpdateReceiptPathAsync(ReceiptId, OrganizationId, NewPath)).ReturnsAsync(1);

        var (status, path) = await CreateManager().MatchReceiptFileAsync(OrganizationId, ReceiptId, "  root/scan.jpg  ");

        Assert.Equal(ReceiptFileMatchStatus.Matched, status);
        Assert.Equal(NewPath, path);
        _fileService.Verify(f => f.RelocateStoredImageAsync("root/scan.jpg", OrganizationId, "Denver", "receipts", "RC-000000001", 2048), Times.Once);
        _fileService.Verify(f => f.DeleteStoredFileAsync("org/Denver/receipts/old.jpg"), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("ORG/Denver/receipts/RC-000000001.JPG")]
    public async Task DoesNotDeleteWhenNoOldFileOrSameFile(string? previousPath)
    {
        SetupReceipt(previousPath);
        SetupMove(new StoredImageRelocation { NewPath = NewPath });
        _adminStorageRepository.Setup(r => r.UpdateReceiptPathAsync(ReceiptId, OrganizationId, NewPath)).ReturnsAsync(1);

        var (status, _) = await CreateManager().MatchReceiptFileAsync(OrganizationId, ReceiptId, "root/scan.jpg");

        Assert.Equal(ReceiptFileMatchStatus.Matched, status);
        _fileService.Verify(f => f.DeleteStoredFileAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task MissingReceipt()
    {
        var (status, path) = await CreateManager().MatchReceiptFileAsync(OrganizationId, ReceiptId, "root/scan.jpg");

        Assert.Equal(ReceiptFileMatchStatus.ReceiptNotFound, status);
        Assert.Null(path);
        _fileService.Verify(f => f.RelocateStoredImageAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<int>()), Times.Never);
    }

    [Theory]
    [InlineData(true, NewPath)]
    [InlineData(false, "")]
    public async Task MissingFile(bool missing, string newPath)
    {
        SetupReceipt("old.jpg");
        SetupMove(new StoredImageRelocation { Missing = missing, NewPath = newPath });

        var (status, _) = await CreateManager().MatchReceiptFileAsync(OrganizationId, ReceiptId, "root/scan.jpg");

        Assert.Equal(ReceiptFileMatchStatus.FileNotFound, status);
        _adminStorageRepository.Verify(r => r.UpdateReceiptPathAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task PathNotSavedKeepsOldFile()
    {
        SetupReceipt("old.jpg");
        SetupMove(new StoredImageRelocation { NewPath = NewPath });
        _adminStorageRepository.Setup(r => r.UpdateReceiptPathAsync(ReceiptId, OrganizationId, NewPath)).ReturnsAsync(0);

        var (status, _) = await CreateManager().MatchReceiptFileAsync(OrganizationId, ReceiptId, "root/scan.jpg");

        Assert.Equal(ReceiptFileMatchStatus.PathNotSaved, status);
        _fileService.Verify(f => f.DeleteStoredFileAsync(It.IsAny<string>()), Times.Never);
    }

    #region Private Helpers

    private void SetupReceipt(string? receiptPath)
    {
        _maintenanceRepository.Setup(r => r.GetReceiptByIdAsync(ReceiptId, OrganizationId)).ReturnsAsync(new Receipt { ReceiptId = ReceiptId, OrganizationId = OrganizationId, OfficeId = 5, ReceiptCode = "RC-000000001", ReceiptPath = receiptPath });
        _organizationRepository.Setup(r => r.GetOfficeByIdAsync(5, OrganizationId)).ReturnsAsync(new Office { OfficeId = 5, Name = "Denver" });
    }

    private void SetupMove(StoredImageRelocation relocation)
    {
        _fileService.Setup(f => f.RelocateStoredImageAsync(It.IsAny<string>(), OrganizationId, It.IsAny<string?>(), "receipts", It.IsAny<string?>(), 2048)).ReturnsAsync(relocation);
    }

    private MaintenanceManager CreateManager()
    {
        return new MaintenanceManager(_maintenanceRepository.Object, _organizationRepository.Object, _adminStorageRepository.Object, _fileService.Object);
    }

    #endregion
}
