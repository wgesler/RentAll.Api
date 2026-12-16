using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// The small Domain helpers that were moved out of controllers during the API cleanup.
/// </summary>
public class DomainHelperTests
{
    #region ShareToken

    [Fact]
    public void ShareToken_Normalize_RemovesInvisibleCharactersAndFixesDashes()
    {
        var token = "  ab­c​d‌e‍f﻿g–h—i−j－k  ";

        Assert.Equal("abcdefg-h-i-j-k", ShareToken.Normalize(token));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ShareToken_Normalize_BlankReturnsEmpty(string? token)
    {
        Assert.Equal(string.Empty, ShareToken.Normalize(token!));
    }

    [Fact]
    public void ShareToken_Normalize_LeavesNormalTokenAlone()
    {
        Assert.Equal("Ab_c-9", ShareToken.Normalize("Ab_c-9"));
    }

    [Fact]
    public void ShareToken_Generate_IsUrlSafe()
    {
        var token = ShareToken.Generate();

        Assert.Equal(43, token.Length);
        Assert.DoesNotContain('+', token);
        Assert.DoesNotContain('/', token);
        Assert.DoesNotContain('=', token);
        Assert.NotEqual(token, ShareToken.Generate());
    }

    [Fact]
    public void ShareToken_ComputeSha256Hex_IsUpperHex()
    {
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", ShareToken.ComputeSha256Hex("abc"));
    }

    #endregion

    #region Photo Scopes

    [Fact]
    public void InspectionPhotoScope_Build_TrimsAndUsesDefaults()
    {
        Assert.Equal("Denver/inspection/P1", InspectionPhotoScope.Build(" Denver ", " P1 "));
        Assert.Equal("global/inspection/unknown-property", InspectionPhotoScope.Build(null, "  "));
    }

    [Fact]
    public void InspectionPhotoScope_ForExistingPath_UsesInspectionFolderOnlyWhenPathHasIt()
    {
        Assert.Equal("Denver/inspection/P1", InspectionPhotoScope.ForExistingPath("Denver", "P1", "org/Denver/Inspection/P1/a.jpg"));
        Assert.Equal("Denver", InspectionPhotoScope.ForExistingPath(" Denver ", "P1", "org/Denver/a.jpg"));
        Assert.Equal("global", InspectionPhotoScope.ForExistingPath(null, "P1", null));
    }

    [Fact]
    public void ListingPhotoScope_Build_TrimsAndUsesDefaults()
    {
        Assert.Equal("Denver/listings/P1", ListingPhotoScope.Build(" Denver ", " P1 "));
        Assert.Equal("global/listings/unknown-property", ListingPhotoScope.Build("", null));
    }

    #endregion

    #region DefaultOrgAdmin

    [Theory]
    [InlineData("admin@rentall.com", true)]
    [InlineData("Admin@RentAll.com", true)]
    [InlineData("joe@rentall.com", false)]
    [InlineData("myadmin@rentall.com", false)]
    [InlineData("", false)]
    public void DefaultOrgAdmin_IsDefaultOrgAdmin_ChecksEmailPrefix(string email, bool expected)
    {
        Assert.Equal(expected, DefaultOrgAdmin.IsDefaultOrgAdmin(new User { Email = email }));
    }

    [Theory]
    [InlineData("admin@rentall.com", false, true)]
    [InlineData("joe@rentall.com", true, true)]
    [InlineData("joe@rentall.com", false, false)]
    public void DefaultOrgAdmin_CanChangeOwnAccess_AllowsDefaultAdminAndMarkedUsers(string email, bool ableToChangeRoles, bool expected)
    {
        Assert.Equal(expected, DefaultOrgAdmin.CanChangeOwnAccess(new User { Email = email, AbleToChangeRoles = ableToChangeRoles }));
    }

    #endregion

    #region TicketAccess

    [Theory]
    [InlineData("Housekeeping", true)]
    [InlineData("Inspector", true)]
    [InlineData("Facilities", true)]
    [InlineData("Facilities, Housekeeping", true)]
    [InlineData("Inspector,Agent", false)]
    [InlineData("Facilities,Admin", false)]
    [InlineData("Vendor", false)]
    [InlineData("", false)]
    public void TicketAccess_SeesOnlyOwnTickets_FieldStaffWithoutOfficeRole(string userGroups, bool expected)
    {
        Assert.Equal(expected, TicketAccess.SeesOnlyOwnTickets(userGroups));
    }

    [Fact]
    public void TicketAccess_IsOwnTicket_AssignedOrOpenedAndUnassigned()
    {
        var user = Guid.NewGuid();
        Assert.True(TicketAccess.IsOwnTicket(new Ticket { AssigneeId = user, CreatedBy = Guid.NewGuid() }, user));
        Assert.True(TicketAccess.IsOwnTicket(new Ticket { AssigneeId = null, CreatedBy = user }, user));
        Assert.False(TicketAccess.IsOwnTicket(new Ticket { AssigneeId = Guid.NewGuid(), CreatedBy = user }, user));
        Assert.False(TicketAccess.IsOwnTicket(new Ticket { AssigneeId = null, CreatedBy = Guid.NewGuid() }, user));
    }

    #endregion

    #region BankAccountNumber

    [Theory]
    [InlineData("12345678", true)]
    [InlineData("1234 5678", true)]
    [InlineData("12-34-56", true)]
    [InlineData("****5678", false)]
    [InlineData("123", false)]
    [InlineData("12a45", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void BankAccountNumber_IsClear(string? value, bool expected)
    {
        Assert.Equal(expected, BankAccountNumber.IsClear(value));
    }

    [Fact]
    public void BankAccountNumber_ClearOrNull_ReturnsDigitsOrNull()
    {
        Assert.Equal("123456", BankAccountNumber.ClearOrNull("12-34 56"));
        Assert.Null(BankAccountNumber.ClearOrNull("****3456"));
    }

    [Theory]
    [InlineData("1234567890", "7890")]
    [InlineData("1234", "1234")]
    [InlineData("12", "12")]
    [InlineData("", "")]
    public void BankAccountNumber_LastFour(string value, string expected)
    {
        Assert.Equal(expected, BankAccountNumber.LastFour(value));
    }

    #endregion

    #region TicketHtml

    [Fact]
    public void TicketHtml_PrepareForSave_RemovesInlineImageData()
    {
        var html = "<p>Hi</p><img src=\"data:image/png;base64,AAAA\" data-ticket-image-path=\"org/ticketimage/a.png\">";

        Assert.Equal("<p>Hi</p><img src=\"\" data-ticket-image-path=\"org/ticketimage/a.png\">", TicketHtml.PrepareForSave(html));
        Assert.Equal(string.Empty, TicketHtml.PrepareForSave(null));
    }

    [Fact]
    public void TicketHtml_ExtractImagePaths_KeepsOnlyTicketImagesOnce()
    {
        var html = "<img data-ticket-image-path=\"org/ticketimage/a.png\"><img data-ticket-image-path=\"ORG/TicketImage/A.png\"><img data-ticket-image-path=\"org/photos/b.png\">";

        var paths = TicketHtml.ExtractImagePaths(html);

        Assert.Single(paths);
        Assert.Contains("org/ticketimage/a.png", paths);
        Assert.Empty(TicketHtml.ExtractImagePaths(null));
    }

    #endregion

    #region ContactIdentification

    [Fact]
    public void ContactIdentification_Normalize_StripsHyphensAndBlank()
    {
        Assert.Equal("123456789", ContactIdentification.NormalizeIdentificationNumber(" 123-45-6789 "));
        Assert.Null(ContactIdentification.NormalizeIdentificationNumber("  "));
        Assert.Null(ContactIdentification.NormalizeIdentificationNumber(null));
    }

    [Fact]
    public void ContactIdentification_Format_ShowsSsnAndEin()
    {
        Assert.Equal("123-45-6789", ContactIdentification.FormatIdentificationNumber((int)OwnerIdType.SocialSecurity, "123456789"));
        Assert.Equal("12-3456789", ContactIdentification.FormatIdentificationNumber((int)OwnerIdType.EmployerIdentification, "123-456789"));
        Assert.Equal("12345", ContactIdentification.FormatIdentificationNumber((int)OwnerIdType.SocialSecurity, "12345"));
        Assert.Equal("123456789", ContactIdentification.FormatIdentificationNumber(null, "123456789"));
    }

    #endregion
}
