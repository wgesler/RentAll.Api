using Moq;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// OrganizationManager.GetOwnerFormStateFormsAsync (public owner form state forms), moved out of CommonController.
/// </summary>
public class OrganizationManagerStateFormTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();

    private readonly Mock<IOrganizationRepository> _organizationRepository = new();

    [Fact]
    public async Task NoStateGivenLoadsAllStateFormsPlusOwnersState()
    {
        SetupForms("XX", "All states form");
        SetupForms("CO", "Colorado form");

        var forms = await CreateManager().GetOwnerFormStateFormsAsync(OrganizationId, "CO", null);

        Assert.Equal(new[] { "All states form", "Colorado form" }, forms.Select(f => f.FormName).ToArray());
    }

    [Theory]
    [InlineData("")]
    [InlineData("COL")]
    [InlineData("XX")]
    public async Task OwnerStateThatIsBlankOrNotTwoLettersOrXxLoadsOnlyXx(string ownerState)
    {
        SetupForms("XX", "All states form");

        var forms = await CreateManager().GetOwnerFormStateFormsAsync(OrganizationId, ownerState, "  ");

        Assert.Single(forms);
        _organizationRepository.Verify(r => r.GetStateFormsAsync(OrganizationId.ToString(), "XX"), Times.Once);
        _organizationRepository.Verify(r => r.GetStateFormsAsync(It.IsAny<string>(), It.Is<string>(s => s != "XX")), Times.Never);
    }

    [Fact]
    public async Task RequestedStateLoadsOnlyThatStateUppercased()
    {
        SetupForms("TX", "Texas form");

        var forms = await CreateManager().GetOwnerFormStateFormsAsync(OrganizationId, "CO", " tx ");

        Assert.Equal("Texas form", Assert.Single(forms).FormName);
        _organizationRepository.Verify(r => r.GetStateFormsAsync(It.IsAny<string>(), "XX"), Times.Never);
        _organizationRepository.Verify(r => r.GetStateFormsAsync(It.IsAny<string>(), "CO"), Times.Never);
    }

    [Fact]
    public async Task RequestedStateNotTwoLettersReturnsNothing()
    {
        var forms = await CreateManager().GetOwnerFormStateFormsAsync(OrganizationId, "CO", "TEX");

        Assert.Empty(forms);
        _organizationRepository.Verify(r => r.GetStateFormsAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    #region Private Helpers

    private void SetupForms(string stateCode, string formName)
    {
        _organizationRepository.Setup(r => r.GetStateFormsAsync(OrganizationId.ToString(), stateCode)).ReturnsAsync(new[] { new StateForm { StateCode = stateCode, FormName = formName } });
    }

    private OrganizationManager CreateManager()
    {
        return new OrganizationManager(null!, _organizationRepository.Object);
    }

    #endregion
}
