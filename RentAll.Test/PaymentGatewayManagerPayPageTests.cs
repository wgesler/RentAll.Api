using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using RentAll.Domain.Configuration;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// PaymentGatewayManager pay page rules: the contact-only stand-in reservation, who pays (Tenant Incidentals tenant), and whether the payer is the reservation's contact.
/// </summary>
public class PaymentGatewayManagerPayPageTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();

    private readonly Mock<IReservationRepository> _reservationRepository = new();

    [Fact]
    public void ContactOnlyReservation_UsesContactIdCodeAndName()
    {
        var contact = new Contact { ContactId = Guid.NewGuid(), OrganizationId = OrganizationId, ContactCode = "CT-000000005", FirstName = " Ann ", LastName = "Lee", CompanyName = "Lee LLC" };

        var reservation = CreateManager().BuildContactOnlyPaymentReservation(contact, 4);

        Assert.Equal(contact.ContactId, reservation.ReservationId);
        Assert.Equal(OrganizationId, reservation.OrganizationId);
        Assert.Equal(4, reservation.OfficeId);
        Assert.Equal("CT-000000005", reservation.ReservationCode);
        Assert.Equal("CT-000000005", reservation.ExternalRefNo);
        Assert.Equal(new List<Guid> { contact.ContactId }, reservation.ContactIds);
        Assert.Equal("Ann Lee", reservation.ContactName);
        Assert.Equal("Ann Lee", reservation.TenantName);
    }

    [Fact]
    public void ContactOnlyReservation_NoPersonNameFallsBackToCompany()
    {
        var contact = new Contact { ContactId = Guid.NewGuid(), FirstName = " ", LastName = null, CompanyName = " Lee LLC ", DisplayName = "Lee" };

        var reservation = CreateManager().BuildContactOnlyPaymentReservation(contact, 4);

        Assert.Equal("Lee LLC", reservation.ContactName);
    }

    [Fact]
    public void PayerIsReservationContact_Rules()
    {
        var mainContact = Guid.NewGuid();
        var reservation = new Reservation { ContactIds = new List<Guid> { mainContact } };

        Assert.True(PaymentGatewayManager.PayerIsReservationContact(reservation, null, isContactOnly: false));
        Assert.True(PaymentGatewayManager.PayerIsReservationContact(reservation, Guid.Empty, isContactOnly: false));
        Assert.True(PaymentGatewayManager.PayerIsReservationContact(reservation, mainContact, isContactOnly: false));
        Assert.False(PaymentGatewayManager.PayerIsReservationContact(reservation, Guid.NewGuid(), isContactOnly: false));
        Assert.False(PaymentGatewayManager.PayerIsReservationContact(reservation, null, isContactOnly: true));
    }

    [Fact]
    public async Task TenantIncidentalsPayer_MainContactPaysAsReservationContact()
    {
        var mainContact = Guid.NewGuid();
        var reservation = new Reservation { ReservationId = Guid.NewGuid(), OrganizationId = OrganizationId, ContactIds = new List<Guid> { mainContact } };
        var manager = CreateManager();

        Assert.Equal(((Guid?)null, (string?)null), await manager.ResolveTenantIncidentalsPayerAsync(reservation, null));
        Assert.Equal(((Guid?)null, (string?)null), await manager.ResolveTenantIncidentalsPayerAsync(reservation, mainContact));
        _reservationRepository.Verify(r => r.GetTenantIncidentalsByReservationIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task TenantIncidentalsPayer_TenantOfCompanyReservation()
    {
        var tenant = Guid.NewGuid();
        var reservation = new Reservation { ReservationId = Guid.NewGuid(), OrganizationId = OrganizationId, ContactIds = new List<Guid> { Guid.NewGuid() }, CompanyId = Guid.NewGuid() };
        _reservationRepository.Setup(r => r.GetTenantIncidentalsByReservationIdAsync(reservation.ReservationId, OrganizationId)).ReturnsAsync(new TenantIncidentals { TenantContactId = tenant });

        var (payerId, error) = await CreateManager().ResolveTenantIncidentalsPayerAsync(reservation, tenant);

        Assert.Equal(tenant, payerId);
        Assert.Null(error);
    }

    [Fact]
    public async Task TenantIncidentalsPayer_AnyoneElseIsRefused()
    {
        var reservation = new Reservation { ReservationId = Guid.NewGuid(), OrganizationId = OrganizationId, ContactIds = new List<Guid> { Guid.NewGuid() }, CompanyId = null };

        var (payerId, error) = await CreateManager().ResolveTenantIncidentalsPayerAsync(reservation, Guid.NewGuid());

        Assert.Null(payerId);
        Assert.Equal("This contact is not the reservation's contact or its Tenant Incidentals tenant.", error);
    }

    #region Private Helpers

    private PaymentGatewayManager CreateManager()
    {
        return new PaymentGatewayManager(null!, null!, null!, null!, null!, null!, _reservationRepository.Object, null!, null!, null!, null!, Options.Create(new SendGridSettings()), Options.Create(new NumberSettings()), NullLogger<PaymentGatewayManager>.Instance);
    }

    #endregion
}
