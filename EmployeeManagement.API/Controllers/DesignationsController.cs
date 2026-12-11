using System.ComponentModel.DataAnnotations;
using EmployeeManagement.API.Mappings;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Designations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DesignationsController : ControllerBase
{
    private readonly IDesignationService _designationService;

    public DesignationsController(IDesignationService designationService)
    {
        _designationService = designationService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,HR,Manager")]
    [ProducesResponseType(typeof(PagedResult<DesignationResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<DesignationResponseDto>>> GetAll(
        [FromQuery] DesignationQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        var pagedDesignations = await _designationService.GetPagedDesignationsAsync(queryParameters, cancellationToken);

        var response = new PagedResult<DesignationResponseDto>
        {
            Items = pagedDesignations.Items.Select(d => d.ToResponseDto()).ToList(),
            PageNumber = pagedDesignations.PageNumber,
            PageSize = pagedDesignations.PageSize,
            TotalCount = pagedDesignations.TotalCount
        };

        return Ok(response);
    }

    [HttpGet("lookup")]
    [ProducesResponseType(typeof(IReadOnlyList<DesignationLookupDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DesignationLookupDto>>> GetLookup(CancellationToken cancellationToken)
    {
        var designations = await _designationService.GetAllDesignationsAsync(cancellationToken);
        var result = designations
            .Where(d => d.IsActive)
            .OrderBy(d => d.Level)
            .ThenBy(d => d.Title)
            .Select(d => new DesignationLookupDto
            {
                Id = d.Id,
                Title = d.Title,
                Level = d.Level,
                IsActive = d.IsActive
            })
            .ToList();

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,HR,Manager")]
    [ProducesResponseType(typeof(DesignationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DesignationResponseDto>> GetById([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        var designation = await _designationService.GetDesignationByIdAsync(id, cancellationToken);
        return Ok(designation.ToResponseDto());
    }

    [HttpPost]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(typeof(DesignationResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DesignationResponseDto>> Create(
        [FromBody] CreateDesignationRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _designationService.CreateDesignationAsync(request.ToEntity(), cancellationToken);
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
        [FromBody] UpdateDesignationRequestDto request,
        CancellationToken cancellationToken)
    {
        await _designationService.UpdateDesignationAsync(id, request.ToEntity(), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        await _designationService.DeactivateDesignationAsync(id, cancellationToken);
        return NoContent();
    }
}
