using Microsoft.AspNetCore.Authorization;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;

namespace RentAll.Api.Controllers;

[ApiController]
[Route("api/sidebar")]
[Authorize]
public sealed class SidebarController : BaseController
{
    private readonly ICommonRepository _commonRepository;
    private readonly IAccountingManager _accountingManager;
    private readonly ILogger<SidebarController> _logger;

    public SidebarController(
        ICommonRepository commonRepository,
        IAccountingManager accountingManager,
        ILogger<SidebarController> logger)
    {
        _commonRepository = commonRepository;
        _accountingManager = accountingManager;
        _logger = logger;
    }

    [HttpGet("attention-summary")]
    public async Task<IActionResult> GetAttentionSummaryAsync()
    {
        try
        {
            return Ok(await LoadSummaryAsync());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading sidebar attention summary");
            return ServerError("An error occurred while loading sidebar attention indicators");
        }
    }

    private async Task<SidebarAttentionSummaryDto> LoadSummaryAsync()
    {
        var organizationId = CurrentOrganizationId;
        var officeAccess = CurrentOfficeAccess;
        var currentUserId = CurrentUser;
        var countsTask = _commonRepository.GetSidebarAttentionCountsAsync(organizationId, officeAccess, currentUserId);
        var depositCountTask = _accountingManager.CountSecurityDepositsNeedingAttentionAsync(organizationId, officeAccess);
        await Task.WhenAll(countsTask, depositCountTask);
        var depositCount = depositCountTask.Result;

        return new SidebarAttentionSummaryDto(countsTask.Result.AssignedTicketCount, countsTask.Result.NewLeadCount,
            depositCount, countsTask.Result.PendingReceiptDraftCount);
    }
}
