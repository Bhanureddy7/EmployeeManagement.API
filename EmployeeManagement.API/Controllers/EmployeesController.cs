using System.ComponentModel.DataAnnotations;
using EmployeeManagement.API.Extensions;
using EmployeeManagement.API.Mappings;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Employees;
using EmployeeManagement.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,HR,Manager")]
    [ProducesResponseType(typeof(PagedResult<EmployeeResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<EmployeeResponseDto>>> GetAll(
        [FromQuery] EmployeeQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        var pagedEmployees = await _employeeService.GetPagedEmployeesAsync(
            queryParameters,
            User.GetRequiredUserId(),
            User.HasCompanyWideAccess(),
            cancellationToken);

        var response = new PagedResult<EmployeeResponseDto>
        {
            Items = pagedEmployees.Items.Select(e => e.ToResponseDto()).ToList(),
            PageNumber = pagedEmployees.PageNumber,
            PageSize = pagedEmployees.PageSize,
            TotalCount = pagedEmployees.TotalCount
        };

        return Ok(response);
    }

    [HttpGet("lookup")]
    [ProducesResponseType(typeof(PagedResult<EmployeeLookupDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<EmployeeLookupDto>>> GetLookup(
        [FromQuery] string? search = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new EmployeeQueryParametersDto
        {
            Search = search,
            Status = EmployeeStatus.Active,
            PageNumber = Math.Max(1, pageNumber),
            PageSize = Math.Clamp(pageSize, 1, 50)
        };

        var paged = await _employeeService.GetPagedEmployeesAsync(
            query,
            User.GetRequiredUserId(),
            User.HasCompanyWideAccess(),
            cancellationToken);

        var result = new PagedResult<EmployeeLookupDto>
        {
            Items = paged.Items.Select(e => new EmployeeLookupDto
            {
                Id = e.Id,
                EmployeeCode = e.EmployeeCode,
                FirstName = e.FirstName,
                LastName = e.LastName
            }).ToList(),
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,HR,Manager,Employee")]
    [ProducesResponseType(typeof(EmployeeResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeResponseDto>> GetById([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        var employee = await _employeeService.GetEmployeeByIdAsync(
            id,
            User.GetRequiredUserId(),
            User.HasCompanyWideAccess(),
            User.CanAccessDirectReports(),
            cancellationToken);
        return Ok(employee.ToResponseDto());
    }

    [HttpPost]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(typeof(EmployeeResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeResponseDto>> Create(
        [FromBody] CreateEmployeeRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _employeeService.CreateEmployeeAsync(request.ToEntity(), cancellationToken);
        var response = created.ToResponseDto();
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        [Range(1, int.MaxValue)] int id,
        [FromBody] UpdateEmployeeRequestDto request,
        CancellationToken cancellationToken)
    {
        await _employeeService.UpdateEmployeeAsync(id, request.ToEntity(), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        await _employeeService.SoftDeleteEmployeeAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("department/{departmentId:int}")]
    [Authorize(Roles = "Admin,HR,Manager")]
    [ProducesResponseType(typeof(IReadOnlyList<EmployeeResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<EmployeeResponseDto>>> GetByDepartment(
        [Range(1, int.MaxValue)] int departmentId,
        CancellationToken cancellationToken)
    {
        var employees = await _employeeService.GetEmployeesByDepartmentAsync(
            departmentId,
            User.GetRequiredUserId(),
            User.HasCompanyWideAccess(),
            cancellationToken);
        var response = employees.Select(e => e.ToResponseDto()).ToList();
        return Ok(response);
    }

    [HttpGet("{managerId:int}/direct-reports")]
    [Authorize(Roles = "Admin,HR,Manager")]
    [ProducesResponseType(typeof(IReadOnlyList<EmployeeResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<EmployeeResponseDto>>> GetDirectReports(
        [Range(1, int.MaxValue)] int managerId,
        CancellationToken cancellationToken)
    {
        var directReports = await _employeeService.GetDirectReportsAsync(
            managerId,
            User.GetRequiredUserId(),
            User.HasCompanyWideAccess(),
            cancellationToken);
        var response = directReports.Select(e => e.ToResponseDto()).ToList();
        return Ok(response);
    }
}
