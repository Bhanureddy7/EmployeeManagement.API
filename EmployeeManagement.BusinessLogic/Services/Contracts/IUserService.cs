using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Users;

namespace EmployeeManagement.BusinessLogic.Services.Contracts;

public interface IUserService
{
    Task<PagedResult<UserResponseDto>> GetPagedUsersAsync(
        int adminUserId,
        UserQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default);

    Task<UserResponseDto> GetUserByIdAsync(
        int adminUserId,
        int userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RoleOptionDto>> GetAllRolesAsync(
        int adminUserId,
        CancellationToken cancellationToken = default);

    Task<UserResponseDto> CreateUserAsync(
        int adminUserId,
        CreateUserRequestDto request,
        CancellationToken cancellationToken = default);

    Task<UserResponseDto> UpdateUserAsync(
        int adminUserId,
        int userId,
        UpdateUserRequestDto request,
        CancellationToken cancellationToken = default);

    Task<UserResponseDto> SetUserStatusAsync(
        int adminUserId,
        int userId,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task<AdminResetPasswordResponseDto> ResetPasswordAsync(
        int adminUserId,
        int userId,
        CancellationToken cancellationToken = default);
}
