using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// ContactManager.AppendPropertyCodeToContactsAsync, moved out of ContactController.
/// </summary>
public class ContactManagerPropertyCodeTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private const string OfficeAccess = "1,2";

    private readonly Mock<IContactRepository> _contactRepository = new();

    [Fact]
    public async Task AddsCodeToContactsThatDoNotHaveItAndCounts()
    {
        var needsCode = new Contact { ContactId = Guid.NewGuid(), Properties = new List<string> { "A1", " ", "a1" } };
        var hasCode = new Contact { ContactId = Guid.NewGuid(), Properties = new List<string> { " p100 " } };
        var notRequested = new Contact { ContactId = Guid.NewGuid(), Properties = new List<string>() };
        var notAccessible = Guid.NewGuid();
        _contactRepository.Setup(r => r.GetContactsByOfficeIdAsync(OrganizationId, OfficeAccess)).ReturnsAsync(new[] { needsCode, hasCode, notRequested });

        var (requested, updated) = await CreateManager().AppendPropertyCodeToContactsAsync(OrganizationId, OfficeAccess, new[] { needsCode.ContactId, hasCode.ContactId, needsCode.ContactId, notAccessible }, "  P100 ", CurrentUser);

        Assert.Equal(3, requested);
        Assert.Equal(1, updated);
        Assert.Equal(new List<string> { "A1", "P100" }, needsCode.Properties);
        Assert.Equal(CurrentUser, needsCode.ModifiedBy);
        Assert.Equal(new List<string> { " p100 " }, hasCode.Properties);
        _contactRepository.Verify(r => r.UpdateByIdAsync(needsCode), Times.Once);
        _contactRepository.Verify(r => r.UpdateByIdAsync(hasCode), Times.Never);
        _contactRepository.Verify(r => r.UpdateByIdAsync(notRequested), Times.Never);
    }

    [Fact]
    public async Task NoValidContactIdsReturnsZeroWithoutLoading()
    {
        var (requested, updated) = await CreateManager().AppendPropertyCodeToContactsAsync(OrganizationId, OfficeAccess, new[] { Guid.Empty }, "P100", CurrentUser);

        Assert.Equal(0, requested);
        Assert.Equal(0, updated);
        _contactRepository.Verify(r => r.GetContactsByOfficeIdAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    #region Private Helpers

    private ContactManager CreateManager()
    {
        return new ContactManager(_contactRepository.Object, null!, null!, null!, null!, null!, null!, NullLogger<ContactManager>.Instance);
    }

    #endregion
}
