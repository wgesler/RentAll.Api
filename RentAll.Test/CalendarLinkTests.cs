using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Moq;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;

namespace RentAll.Test;

/// <summary>
/// Property calendar (.ics) links: new links always use JwtSettings:SecretKey, and links made before the December 2026 key change
/// are accepted only while CalendarSettings:PreviousSecretKey is set. The previous key never works for sign-in.
/// </summary>
public class CalendarLinkTests
{
    private const string CurrentKey = "current-test-key-not-a-real-secret-0123456789";
    private const string PreviousKey = "previous-test-key-not-a-real-secret-9876543210";
    private static readonly Guid PropertyId = Guid.NewGuid();
    private static readonly Guid OrganizationId = Guid.NewGuid();

    private readonly Mock<IPropertyRepository> _propertyRepository = new();
    private readonly Mock<IReservationRepository> _reservationRepository = new();

    #region Link code
    [Theory]
    [InlineData(null)]
    [InlineData(PreviousKey)]
    public void NewLink_AlwaysUsesTheCurrentKey(string? previousKey)
    {
        var service = CreateService(previousKey);

        var token = service.GeneratePropertyCalendarToken(PropertyId, OrganizationId);

        Assert.Equal(TokenFor(CurrentKey), token);
        Assert.True(service.IsValidPropertyCalendarToken(PropertyId, OrganizationId, token));
    }

    [Fact]
    public void OldLink_IsAcceptedWhenThePreviousKeyIsSet()
    {
        Assert.True(CreateService(PreviousKey).IsValidPropertyCalendarToken(PropertyId, OrganizationId, TokenFor(PreviousKey)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void OldLink_IsRejectedWhenThePreviousKeyIsNotSet(string? previousKey)
    {
        Assert.False(CreateService(previousKey).IsValidPropertyCalendarToken(PropertyId, OrganizationId, TokenFor(PreviousKey)));
    }

    [Fact]
    public void OldLink_WorksOnlyForItsOwnPropertyAndCompany()
    {
        var service = CreateService(PreviousKey);

        Assert.False(service.IsValidPropertyCalendarToken(Guid.NewGuid(), OrganizationId, TokenFor(PreviousKey)));
        Assert.False(service.IsValidPropertyCalendarToken(PropertyId, Guid.NewGuid(), TokenFor(PreviousKey)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-real-code")]
    public void WrongLink_IsRejected(string token)
    {
        Assert.False(CreateService(PreviousKey).IsValidPropertyCalendarToken(PropertyId, OrganizationId, token));
    }

    [Fact]
    public void LinkMadeWithAnyOtherKey_IsRejected()
    {
        Assert.False(CreateService(PreviousKey).IsValidPropertyCalendarToken(PropertyId, OrganizationId, TokenFor("some-other-key-not-a-real-secret-55555")));
    }
    #endregion

    #region Calendar feed
    [Theory]
    [InlineData(CurrentKey)]
    [InlineData(PreviousKey)]
    public async Task Feed_ReturnsTheBookings(string key)
    {
        SetupProperty(OrganizationId);
        SetupReservations(new ReservationList { ReservationId = Guid.NewGuid(), ReservationCode = "R-000001", ArrivalDate = Today.AddDays(1), DepartureDate = Today.AddDays(5) });

        var ics = await CreateManager(PreviousKey).BuildPropertyCalendarFeedAsync(PropertyId, OrganizationId, TokenFor(key));

        Assert.NotNull(ics);
        Assert.Contains("Booked (R-000001)", ics);
    }

    [Fact]
    public async Task Feed_PropertyWithNoBookings_IsStillACalendar()
    {
        SetupProperty(OrganizationId);
        SetupReservations();

        var ics = await CreateManager(PreviousKey).BuildPropertyCalendarFeedAsync(PropertyId, OrganizationId, TokenFor(PreviousKey));

        Assert.NotNull(ics);
        Assert.StartsWith("BEGIN:VCALENDAR", ics);
        Assert.DoesNotContain("BEGIN:VEVENT", ics);
    }

    [Theory]
    [InlineData(CurrentKey)]
    [InlineData(PreviousKey)]
    public async Task Feed_PropertyMovedToAnotherCompany_FailsInsteadOfLookingOpen(string key)
    {
        SetupReservations();
        var manager = CreateManager(PreviousKey);

        Assert.Null(await manager.BuildPropertyCalendarFeedAsync(PropertyId, OrganizationId, TokenFor(key)));

        // The property lookup can also return a partner company's property, which must fail the same way.
        SetupProperty(Guid.NewGuid());
        Assert.Null(await manager.BuildPropertyCalendarFeedAsync(PropertyId, OrganizationId, TokenFor(key)));
    }

    [Fact]
    public async Task Feed_RejectedLink_ReadsNothing()
    {
        var ics = await CreateManager(null).BuildPropertyCalendarFeedAsync(PropertyId, OrganizationId, TokenFor(PreviousKey));

        Assert.Null(ics);
        _propertyRepository.VerifyNoOtherCalls();
        _reservationRepository.VerifyNoOtherCalls();
    }
    #endregion

    #region Sign-in
    [Fact]
    public void SignIn_NeverUsesThePreviousKey()
    {
        var signIn = new AuthTokenService(CreateConfiguration(PreviousKey)).GenerateToken(new User { UserId = Guid.NewGuid(), OrganizationId = OrganizationId });

        ValidateSignIn(signIn, CurrentKey);
        Assert.ThrowsAny<SecurityTokenException>(() => ValidateSignIn(signIn, PreviousKey));
    }
    #endregion

    #region Helpers
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static IConfiguration CreateConfiguration(string? previousKey)
    {
        var configuration = new Mock<IConfiguration>();
        var jwtSettings = new Mock<IConfigurationSection>();
        jwtSettings.Setup(s => s["SecretKey"]).Returns(CurrentKey);
        configuration.Setup(c => c.GetSection("JwtSettings")).Returns(jwtSettings.Object);
        configuration.Setup(c => c["JwtSettings:SecretKey"]).Returns(CurrentKey);
        configuration.Setup(c => c["CalendarSettings:PreviousSecretKey"]).Returns(previousKey);
        return configuration.Object;
    }

    private static CalendarService CreateService(string? previousKey)
    {
        var httpClientFactory = new Mock<IHttpClientFactory>();
        httpClientFactory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(() => new HttpClient());
        return new CalendarService(CreateConfiguration(previousKey), httpClientFactory.Object);
    }

    private CalendarManager CreateManager(string? previousKey) => new(CreateService(previousKey), _propertyRepository.Object, _reservationRepository.Object);

    private void SetupProperty(Guid organizationId) =>
        _propertyRepository.Setup(r => r.GetPropertyByIdAsync(PropertyId, OrganizationId)).ReturnsAsync(new Property { PropertyId = PropertyId, OrganizationId = organizationId });

    private void SetupReservations(params ReservationList[] reservations) =>
        _reservationRepository.Setup(r => r.GetReservationActiveListByPropertyIdAsync(PropertyId, OrganizationId)).ReturnsAsync(reservations);

    // The link code written out independently, so a change to how RentAll makes it (which would break every link already in use) fails these tests.
    private static string TokenFor(string key)
    {
        var payload = $"{OrganizationId:N}:{PropertyId:N}";
        return Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(payload)));
    }

    private static void ValidateSignIn(string token, string key)
    {
        new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
        {
            ValidIssuer = "RentAll.Api",
            ValidAudience = "RentAll.Api",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
        }, out _);
    }
    #endregion
}
