using System.ComponentModel.DataAnnotations;
using EmployeeManagement.API.Extensions;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("summary")]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(CancellationToken cancellationToken)
    {
        var summary = await _dashboardService.GetSummaryAsync(cancellationToken);
        return Ok(summary);
    }

    [HttpGet("department-summary")]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(typeof(IReadOnlyList<DepartmentEmployeeCountDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<DepartmentEmployeeCountDto>>> GetDepartmentSummary(
        CancellationToken cancellationToken)
    {
        var summary = await _dashboardService.GetDepartmentSummaryAsync(cancellationToken);
        return Ok(summary);
    }

    [HttpGet("designation-summary")]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(typeof(IReadOnlyList<DesignationEmployeeCountDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<DesignationEmployeeCountDto>>> GetDesignationSummary(
        CancellationToken cancellationToken)
    {
        var summary = await _dashboardService.GetDesignationSummaryAsync(cancellationToken);
        return Ok(summary);
    }

    [HttpGet("recent-hires")]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(typeof(IReadOnlyList<RecentEmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<RecentEmployeeDto>>> GetRecentHires(
        [FromQuery, Range(1, 50)] int count = 5,
        CancellationToken cancellationToken = default)
    {
        var recentHires = await _dashboardService.GetRecentHiresAsync(count, cancellationToken);
        return Ok(recentHires);
    }

    [HttpGet("manager")]
    [Authorize(Roles = "Admin,HR,Manager")]
    [ProducesResponseType(typeof(ManagerDashboardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ManagerDashboardDto>> GetManagerDashboard(
        [FromQuery, Range(1, 50)] int count = 5,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetRequiredUserId();
        var dashboard = await _dashboardService.GetManagerDashboardAsync(userId, count, cancellationToken);
        return Ok(dashboard);
    }

    [HttpGet("employee")]
    [Authorize(Roles = "Admin,HR,Manager,Employee")]
    [ProducesResponseType(typeof(EmployeeDashboardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<EmployeeDashboardDto>> GetEmployeeDashboard(
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetRequiredUserId();
        var dashboard = await _dashboardService.GetEmployeeDashboardAsync(userId, cancellationToken);
        return Ok(dashboard);
    }
}
