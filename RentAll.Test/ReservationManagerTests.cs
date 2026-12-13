using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// ReservationManager: update/delete/deactivate (Accounting decides first) and the external reservation rules.
/// </summary>
public class ReservationManagerTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private static readonly Guid ReservationId = Guid.NewGuid();

    private readonly Mock<IReservationRepository> _reservationRepository = new();
    private readonly Mock<IPropertyRepository> _propertyRepository = new();
    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IAccountingManager> _accountingManager = new();
    private readonly Mock<IOrganizationManager> _organizationManager = new();

    public ReservationManagerTests()
    {
        _reservationRepository.Setup(r => r.UpdateByIdAsync(It.IsAny<Reservation>())).ReturnsAsync((Reservation r) => r);
        _reservationRepository.Setup(r => r.CreateAsync(It.IsAny<Reservation>())).ReturnsAsync((Reservation r) => r);
        _reservationRepository.Setup(r => r.GetReservationListByPropertyIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>())).ReturnsAsync(new List<ReservationList>());
    }

    #region Update / Delete / Deactivate

    [Fact]
    public async Task Update_DeactivatingAsksAccountingFirstAndKeepsInvoiceCounter()
    {
        var existing = new Reservation { ReservationId = ReservationId, OrganizationId = OrganizationId, IsActive = true, CurrentInvoiceNo = 6 };
        var reservation = new Reservation { ReservationId = ReservationId, OrganizationId = OrganizationId, IsActive = false, CurrentInvoiceNo = 1 };

        await CreateManager().UpdateReservationAsync(reservation, existing);

        _accountingManager.Verify(m => m.ValidateReservationDeactivationAllowedAsync(OrganizationId, ReservationId), Times.Once);
        Assert.Equal(6, reservation.CurrentInvoiceNo);
        _reservationRepository.Verify(r => r.UpdateByIdAsync(reservation), Times.Once);
    }

    [Fact]
    public async Task Update_StillActiveSkipsAccountingCheck()
    {
        var existing = new Reservation { ReservationId = ReservationId, OrganizationId = OrganizationId, IsActive = true, CurrentInvoiceNo = 6 };
        var reservation = new Reservation { ReservationId = ReservationId, OrganizationId = OrganizationId, IsActive = true };

        await CreateManager().UpdateReservationAsync(reservation, existing);

        _accountingManager.Verify(m => m.ValidateReservationDeactivationAllowedAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        Assert.Equal(6, reservation.CurrentInvoiceNo);
    }

    [Fact]
    public async Task Update_BlockedDeactivationSavesNothing()
    {
        _accountingManager.Setup(m => m.ValidateReservationDeactivationAllowedAsync(OrganizationId, ReservationId)).ThrowsAsync(new InvalidOperationException("Deposit not returned"));
        var existing = new Reservation { ReservationId = ReservationId, OrganizationId = OrganizationId, IsActive = true };
        var reservation = new Reservation { ReservationId = ReservationId, OrganizationId = OrganizationId, IsActive = false };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateManager().UpdateReservationAsync(reservation, existing));

        Assert.Equal("Deposit not returned", exception.Message);
        _reservationRepository.Verify(r => r.UpdateByIdAsync(It.IsAny<Reservation>()), Times.Never);
    }

    [Fact]
    public async Task Delete_RemovesInvoicesThenReservation()
    {
        var order = new List<string>();
        _accountingManager.Setup(m => m.DeleteInvoicesByReservationIdAsync(OrganizationId, ReservationId, CurrentUser)).Callback(() => order.Add("invoices")).Returns(Task.CompletedTask);
        _reservationRepository.Setup(r => r.DeleteReservationByIdAsync(ReservationId, OrganizationId)).Callback(() => order.Add("reservation")).Returns(Task.CompletedTask);

        await CreateManager().DeleteReservationAsync(OrganizationId, ReservationId, CurrentUser);

        Assert.Equal(new[] { "invoices", "reservation" }, order);
    }

    [Fact]
    public async Task Delete_InvoiceFailureKeepsReservation()
    {
        _accountingManager.Setup(m => m.DeleteInvoicesByReservationIdAsync(OrganizationId, ReservationId, CurrentUser)).ThrowsAsync(new InvalidOperationException("posted invoice"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateManager().DeleteReservationAsync(OrganizationId, ReservationId, CurrentUser));

        _reservationRepository.Verify(r => r.DeleteReservationByIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task Deactivate_ValidatesThenSetsInactive()
    {
        var expected = new ReservationActiveStateResult { ReservationUpdated = true, InvoicesAffected = 2 };
        _reservationRepository.Setup(r => r.SetReservationActiveStateAsync(OrganizationId, ReservationId, false, CurrentUser)).ReturnsAsync(expected);

        var result = await CreateManager().DeactivateReservationAsync(OrganizationId, ReservationId, CurrentUser);

        Assert.Same(expected, result);
        _accountingManager.Verify(m => m.ValidateReservationDeactivationAllowedAsync(OrganizationId, ReservationId), Times.Once);
    }

    #endregion

    #region External Reservations

    [Fact]
    public async Task ExternalAgent_OwnerReservationNeedsNoAgent()
    {
        var (success, agentId, error) = await CreateManager().ResolveExternalAgentAsync(OrganizationId, (int)ReservationType.Owner, null);

        Assert.True(success);
        Assert.Null(agentId);
        Assert.Null(error);
    }

    [Fact]
    public async Task ExternalAgent_CodeMustBelongToOrganization()
    {
        var agentId = Guid.NewGuid();
        _organizationRepository.Setup(r => r.GetAgentByCodeAsync("A-1", OrganizationId)).ReturnsAsync(new Agent { AgentId = agentId });
        var manager = CreateManager();

        Assert.Equal((true, (Guid?)agentId, (string?)null), await manager.ResolveExternalAgentAsync(OrganizationId, (int)ReservationType.Individual, " A-1 "));
        Assert.Equal((false, (Guid?)null, (string?)"agentCode 'B-2' was not found."), await manager.ResolveExternalAgentAsync(OrganizationId, null, "B-2"));
        Assert.Equal((false, (Guid?)null, (string?)"agentCode is required."), await manager.ResolveExternalAgentAsync(OrganizationId, (int)ReservationType.Corporate, " "));
    }

    [Fact]
    public async Task CreateExternalReservation_GetsCode()
    {
        _organizationManager.Setup(m => m.GenerateEntityCodeAsync(OrganizationId, EntityType.Reservation)).ReturnsAsync("R-000000100");
        var reservation = new Reservation { OrganizationId = OrganizationId };

        var created = await CreateManager().CreateExternalReservationAsync(reservation);

        Assert.Equal("R-000000100", created.ReservationCode);
        _reservationRepository.Verify(r => r.CreateAsync(reservation), Times.Once);
    }

    [Fact]
    public async Task ExternalTarget_UnknownProperty()
    {
        var (property, existing, error) = await CreateManager().GetExternalReservationTargetAsync(OrganizationId, " P1 ", "X-1", new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 10));

        Assert.Null(property);
        Assert.Null(existing);
        Assert.Equal("Property 'P1' was not found.", error);
    }

    [Fact]
    public async Task ExternalTarget_OutsideAvailableDates()
    {
        SetupProperty(new Property { PropertyId = Guid.NewGuid(), OrganizationId = OrganizationId, PropertyCode = "P1", AvailableFrom = new DateOnly(2027, 1, 5), AvailableUntil = new DateOnly(2027, 6, 30) });
        var manager = CreateManager();

        Assert.Equal("This property is not available until 1/5/2027.", (await manager.GetExternalReservationTargetAsync(OrganizationId, "P1", "X-1", new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 10))).ErrorMessage);
        Assert.Equal("This property is not available after 6/30/2027.", (await manager.GetExternalReservationTargetAsync(OrganizationId, "P1", "X-1", new DateOnly(2027, 6, 1), new DateOnly(2027, 7, 2))).ErrorMessage);
    }

    [Fact]
    public async Task ExternalTarget_OverlapIsRefusedButOwnReservationIsIgnored()
    {
        var property = new Property { PropertyId = Guid.NewGuid(), OrganizationId = OrganizationId, PropertyCode = "P1" };
        SetupProperty(property);
        var ownId = Guid.NewGuid();
        _reservationRepository.Setup(r => r.GetReservationListByPropertyIdAsync(property.PropertyId, OrganizationId)).ReturnsAsync(new List<ReservationList>
        {
            new() { ReservationId = ownId, ReservationCode = "R-OWN", ArrivalDate = new DateOnly(2027, 2, 1), DepartureDate = new DateOnly(2027, 2, 10) },
            new() { ReservationId = Guid.NewGuid(), ReservationCode = "R-1", ArrivalDate = new DateOnly(2027, 3, 1), DepartureDate = new DateOnly(2027, 3, 10) }
        });
        _reservationRepository.Setup(r => r.GetReservationByPropertyCodeAndExternalRefNoAsync(OrganizationId, "P1", "X-1")).ReturnsAsync(new Reservation { ReservationId = ownId });
        var manager = CreateManager();

        var moved = await manager.GetExternalReservationTargetAsync(OrganizationId, "P1", " X-1 ", new DateOnly(2027, 2, 3), new DateOnly(2027, 2, 12));
        Assert.Null(moved.ErrorMessage);
        Assert.Same(property, moved.Property);
        Assert.Equal(ownId, moved.Existing!.ReservationId);

        var clash = await manager.GetExternalReservationTargetAsync(OrganizationId, "P1", "X-1", new DateOnly(2027, 3, 9), new DateOnly(2027, 3, 12));
        Assert.Equal("The selected dates overlap with an existing reservation R-1.", clash.ErrorMessage);

        var backToBack = await manager.GetExternalReservationTargetAsync(OrganizationId, "P1", "X-1", new DateOnly(2027, 3, 10), new DateOnly(2027, 3, 15));
        Assert.Null(backToBack.ErrorMessage);
    }

    #endregion

    #region Private Helpers

    private void SetupProperty(Property property)
    {
        _propertyRepository.Setup(r => r.GetPropertyByCodeAsync(property.PropertyCode, OrganizationId)).ReturnsAsync(property);
    }

    private ReservationManager CreateManager()
    {
        return new ReservationManager(_reservationRepository.Object, _propertyRepository.Object, _organizationRepository.Object, _accountingManager.Object, _organizationManager.Object);
    }

    #endregion
}
