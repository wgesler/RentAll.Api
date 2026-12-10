namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {
        #region Get

        [HttpGet("user-guide/page")]
        public IActionResult GetUserGuidePage([FromQuery] string topic)
        {
            if (!_userGuidePageService.IsValidTopic(topic))
                return BadRequest("Invalid user guide topic");

            try
            {
                if (!_userGuidePageService.PageExists(topic))
                    return NotFound("User guide page not found");

                if (!_userGuidePageService.CanViewPage(topic, CurrentUserGroups))
                    return Unauthorized("NoAccess");

                return Ok(new UserGuidePageResponseDto { Topic = topic, Html = _userGuidePageService.RenderPageHtml(topic) });
            }
            catch (Exception ex)
            {
                return ServerErrorFromException(ex, "GetUserGuidePage", "An error occurred while retrieving the user guide page");
            }
        }

        #endregion
    }
}
