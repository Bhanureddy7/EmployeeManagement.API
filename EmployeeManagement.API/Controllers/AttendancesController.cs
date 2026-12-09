using System.ComponentModel.DataAnnotations;
using EmployeeManagement.API.Extensions;
using EmployeeManagement.API.Mappings;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Attendance;
using EmployeeManagement.Models.DTOs.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EmployeeManagement.API.Controllers;

[ApiController]
[Route("api/attendance")]
[Authorize]
public class AttendancesController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;

    public AttendancesController(IAttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    [HttpPost("check-in")]
    [Authorize(Roles = "Admin,HR,Manager,Employee")]
    [ProducesResponseType(typeof(AttendanceResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttendanceResponseDto>> CheckIn(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CheckInRequestDto? request = null,
        CancellationToken cancellationToken = default)
    {
        var created = await _attendanceService.CheckInAsync(
            User.GetRequiredUserId(),
            request?.Remarks,
            cancellationToken);

        var response = created.ToResponseDto();
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("check-out")]
    [Authorize(Roles = "Admin,HR,Manager,Employee")]
    [ProducesResponseType(typeof(AttendanceResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttendanceResponseDto>> CheckOut(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CheckOutRequestDto? request = null,
        CancellationToken cancellationToken = default)
    {
        var updated = await _attendanceService.CheckOutAsync(
            User.GetRequiredUserId(),
            request?.Remarks,
            cancellationToken);

        return Ok(updated.ToResponseDto());
    }

    [HttpGet("my")]
    [Authorize(Roles = "Admin,HR,Manager,Employee")]
    [ProducesResponseType(typeof(PagedResult<AttendanceResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<AttendanceResponseDto>>> GetMyAttendance(
        [FromQuery] AttendanceQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        var paged = await _attendanceService.GetMyAttendanceAsync(
            User.GetRequiredUserId(),
            queryParameters.PageNumber,
            queryParameters.PageSize,
            queryParameters.Status,
            queryParameters.FromDate,
            queryParameters.ToDate,
            queryParameters.SortBy,
            queryParameters.SortOrder,
            cancellationToken);

        return Ok(paged.ToResponseDto());
    }

    [HttpGet("team")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(PagedResult<AttendanceResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<AttendanceResponseDto>>> GetTeamAttendance(
        [FromQuery] AttendanceQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        var paged = await _attendanceService.GetTeamAttendanceAsync(
            User.GetRequiredUserId(),
            queryParameters.PageNumber,
            queryParameters.PageSize,
            queryParameters.Status,
            queryParameters.FromDate,
            queryParameters.ToDate,
            queryParameters.DepartmentId,
            queryParameters.Search,
            queryParameters.SortBy,
            queryParameters.SortOrder,
            cancellationToken);

        return Ok(paged.ToResponseDto());
    }

    [HttpGet]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(typeof(PagedResult<AttendanceResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<AttendanceResponseDto>>> GetCompanyAttendance(
        [FromQuery] AttendanceQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        var paged = await _attendanceService.GetCompanyAttendanceAsync(
            User.GetRequiredUserId(),
            queryParameters.PageNumber,
            queryParameters.PageSize,
            queryParameters.Status,
            queryParameters.FromDate,
            queryParameters.ToDate,
            queryParameters.DepartmentId,
            queryParameters.Search,
            queryParameters.SortBy,
            queryParameters.SortOrder,
            cancellationToken);

        return Ok(paged.ToResponseDto());
    }

    [HttpGet("summary")]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(typeof(AttendanceSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AttendanceSummaryDto>> GetSummary(
        [FromQuery] DateTime? date = null,
        CancellationToken cancellationToken = default)
    {
        var summary = await _attendanceService.GetAttendanceSummaryAsync(
            User.GetRequiredUserId(),
            date,
            cancellationToken);

        return Ok(summary.ToSummaryDto());
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,HR,Manager,Employee")]
    [ProducesResponseType(typeof(AttendanceResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttendanceResponseDto>> GetById(
        [Range(1, int.MaxValue)] int id,
        CancellationToken cancellationToken = default)
    {
        var attendance = await _attendanceService.GetAttendanceByIdAsync(
            User.GetRequiredUserId(),
            id,
            cancellationToken);

        return Ok(attendance.ToResponseDto());
    }
}
