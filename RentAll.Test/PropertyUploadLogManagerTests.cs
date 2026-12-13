using Moq;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// PropertyUploadLogManager: the Property Uploads log rows written for the external API.
/// </summary>
public class PropertyUploadLogManagerTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();

    private readonly Mock<ILoggingRepository> _loggingRepository = new();
    private readonly List<PropertyUploadLog> _logs = new();

    public PropertyUploadLogManagerTests()
    {
        _loggingRepository.Setup(r => r.AddPropertyUploadLogAsync(It.IsAny<PropertyUploadLog>())).Callback((PropertyUploadLog log) => _logs.Add(log)).Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task ApiAttempt_WithoutOrganizationIsNotLogged()
    {
        await CreateManager().LogExternalApiAttemptAsync(new ExternalPropertyApiAttemptLog { OrganizationId = Guid.Empty, Operation = "POST /x" }, 200);

        Assert.Empty(_logs);
    }

    [Theory]
    [InlineData(200, "Success")]
    [InlineData(202, "Pending")]
    [InlineData(400, "Failed")]
    [InlineData(500, "Failed")]
    public async Task ApiAttempt_StatusFollowsHttpCode(int httpStatusCode, string expectedStatus)
    {
        await CreateManager().LogExternalApiAttemptAsync(new ExternalPropertyApiAttemptLog { OrganizationId = OrganizationId, Operation = "POST /property/external", EventType = "PropertyCreate", Detail = "detail" }, httpStatusCode);

        var log = Assert.Single(_logs);
        Assert.Equal(expectedStatus, log.Status);
        Assert.Equal($"POST /property/external returned HTTP {httpStatusCode}: detail", log.Message);
    }

    [Fact]
    public async Task ApiAttempt_DefaultDetailAndResponseDetail()
    {
        var manager = CreateManager();

        await manager.LogExternalApiAttemptAsync(new ExternalPropertyApiAttemptLog { OrganizationId = OrganizationId, Operation = "op" }, 200);
        await manager.LogExternalApiAttemptAsync(new ExternalPropertyApiAttemptLog { OrganizationId = OrganizationId, Operation = "op" }, 404);
        await manager.LogExternalApiAttemptAsync(new ExternalPropertyApiAttemptLog { OrganizationId = OrganizationId, Operation = "op", Detail = "ignored" }, 400, "bad field");

        Assert.Equal(new[] { "op returned HTTP 200: OK", "op returned HTTP 404: Request failed", "op returned HTTP 400: bad field" }, _logs.Select(l => l.Message).ToArray());
    }

    [Fact]
    public async Task LongMessagesAndUrlsAreCut()
    {
        var manager = CreateManager();
        var longUrl = "  https://x/" + new string('a', 3000) + "  ";

        await manager.LogExternalApiAttemptAsync(new ExternalPropertyApiAttemptLog { OrganizationId = OrganizationId, Operation = "op", Detail = new string('d', 3000) }, 500);
        await manager.LogPhotoUploadedAsync(OrganizationId, 1, Guid.NewGuid(), Guid.NewGuid(), "P1", Guid.NewGuid(), 7, 0, longUrl);

        Assert.Equal(2500, _logs[0].Message.Length);
        Assert.Equal(2048, _logs[1].Url!.Length);
        Assert.StartsWith("https://x/", _logs[1].Url);
    }

    [Fact]
    public async Task PhotoRows()
    {
        var importId = Guid.NewGuid();
        var manager = CreateManager();

        await manager.LogPhotoImportQueuedAsync(OrganizationId, 1, Guid.NewGuid(), Guid.NewGuid(), "P1", importId, 3);
        await manager.LogPhotoFailedAsync(OrganizationId, 1, Guid.NewGuid(), Guid.NewGuid(), "P1", importId, 2, "https://a", "404");
        await manager.LogPhotoImportFinishedAsync(OrganizationId, 1, Guid.NewGuid(), Guid.NewGuid(), "P1", importId, "Partial", 2, 1);

        Assert.Equal(new[] { "PhotoImport", "Photo", "PhotoImport" }, _logs.Select(l => l.EventType).ToArray());
        Assert.Equal(new[] { "Pending", "Failed", "Partial" }, _logs.Select(l => l.Status).ToArray());
        Assert.Equal($"Photo import queued for P1: 3 URL(s). ImportId={importId}.", _logs[0].Message);
        Assert.Equal("Photo failed for P1 (sort order 2): 404", _logs[1].Message);
        Assert.Equal($"Photo import finished for P1: 2 succeeded, 1 failed. ImportId={importId}.", _logs[2].Message);
    }

    [Fact]
    public async Task SaveFailureIsLoggedAsFailed()
    {
        await CreateManager().LogExternalSaveFailureAsync(OrganizationId, 9, null, "P1", "TicketCreate", "POST /ticket/external", "duplicate key");

        var log = Assert.Single(_logs);
        Assert.Equal("Failed", log.Status);
        Assert.Equal(9, log.OfficeId);
        Assert.Equal("TicketCreate", log.EventType);
        Assert.Equal("POST /ticket/external returned HTTP 500: duplicate key", log.Message);
    }

    #region Private Helpers

    private PropertyUploadLogManager CreateManager()
    {
        return new PropertyUploadLogManager(_loggingRepository.Object);
    }

    #endregion
}
