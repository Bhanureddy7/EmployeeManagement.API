using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Users;
using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Repositories.Contracts;

public interface IUserRepository : IGenericRepository<User>
{
    Task<(bool IsActive, bool MustChangePassword)?> GetSecurityStatusByIdAsync(int userId, CancellationToken cancellationToken = default);

    Task<User?> GetActiveByIdAsync(int userId, CancellationToken cancellationToken = default);

    Task<User?> GetActiveByIdWithRolesAsync(int userId, CancellationToken cancellationToken = default);

    Task<User?> GetActiveByUsernameOrEmailWithRolesAsync(
        string usernameOrEmail,
        CancellationToken cancellationToken = default);

    Task<PagedResult<User>> GetPagedWithDetailsAsync(
        UserQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default);

    Task<User?> GetByIdWithDetailsAsync(int userId, CancellationToken cancellationToken = default);

    Task<User?> GetByIdWithRolesForUpdateAsync(int userId, CancellationToken cancellationToken = default);

    Task<bool> ExistsByUsernameAsync(
        string username,
        int? excludeUserId = null,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(
        string email,
        int? excludeUserId = null,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmployeeIdAsync(
        int employeeId,
        int? excludeUserId = null,
        CancellationToken cancellationToken = default);
}
