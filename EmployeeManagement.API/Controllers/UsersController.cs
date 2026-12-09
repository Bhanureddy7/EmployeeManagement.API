using System.ComponentModel.DataAnnotations;
using EmployeeManagement.API.Extensions;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<UserResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<UserResponseDto>>> GetAll(
        [FromQuery] UserQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        var result = await _userService.GetPagedUsersAsync(
            User.GetRequiredUserId(),
            queryParameters,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponseDto>> GetById(
        [Range(1, int.MaxValue)] int id,
        CancellationToken cancellationToken = default)
    {
        var user = await _userService.GetUserByIdAsync(
            User.GetRequiredUserId(),
            id,
            cancellationToken);

        return Ok(user);
    }

    [HttpGet("roles")]
    [ProducesResponseType(typeof(IReadOnlyList<RoleOptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<RoleOptionDto>>> GetRoles(
        CancellationToken cancellationToken = default)
    {
        var roles = await _userService.GetAllRolesAsync(
            User.GetRequiredUserId(),
            cancellationToken);

        return Ok(roles);
    }

    [HttpPost]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponseDto>> Create(
        [FromBody] CreateUserRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var created = await _userService.CreateUserAsync(
            User.GetRequiredUserId(),
            request,
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponseDto>> Update(
        [Range(1, int.MaxValue)] int id,
        [FromBody] UpdateUserRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var updated = await _userService.UpdateUserAsync(
            User.GetRequiredUserId(),
            id,
            request,
            cancellationToken);

        return Ok(updated);
    }

    [HttpPut("{id:int}/status")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponseDto>> SetStatus(
        [Range(1, int.MaxValue)] int id,
        [FromBody] SetUserStatusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var updated = await _userService.SetUserStatusAsync(
            User.GetRequiredUserId(),
            id,
            request.IsActive!.Value,
            cancellationToken);

        return Ok(updated);
    }

    [HttpPost("{id:int}/reset-password")]
    [ProducesResponseType(typeof(AdminResetPasswordResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminResetPasswordResponseDto>> ResetPassword(
        [Range(1, int.MaxValue)] int id,
        CancellationToken cancellationToken = default)
    {
        var result = await _userService.ResetPasswordAsync(
            User.GetRequiredUserId(),
            id,
            cancellationToken);

        return Ok(result);
    }
}
