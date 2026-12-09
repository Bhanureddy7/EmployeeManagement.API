using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.DataAccess;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Users;
using EmployeeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.DataAccess.Repositories.Implementations;

public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<(bool IsActive, bool MustChangePassword)?> GetSecurityStatusByIdAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            return null;
        }

        var status = await _dbSet
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.IsActive, u.MustChangePassword })
            .FirstOrDefaultAsync(cancellationToken);

        return status is null ? null : (status.IsActive, status.MustChangePassword);
    }

    public async Task<User?> GetActiveByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            return null;
        }

        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken);
    }

    public async Task<User?> GetActiveByIdWithRolesAsync(int userId, CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            return null;
        }

        return await _dbSet
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken);
    }

    public async Task<User?> GetActiveByUsernameOrEmailWithRolesAsync(
        string usernameOrEmail,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(usernameOrEmail))
        {
            return null;
        }

        var normalized = usernameOrEmail.Trim();

        return await _dbSet
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(
                u => u.IsActive && (u.Username == normalized || u.Email == normalized),
                cancellationToken);
    }

    public Task<PagedResult<User>> GetPagedWithDetailsAsync(
        UserQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(queryParameters);

        IQueryable<User> filteredQuery = _dbSet
            .AsNoTracking()
            .Where(u => u.Employee != null && !u.Employee.IsDeleted);

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var searchTerm = queryParameters.Search.Trim();
            filteredQuery = filteredQuery.Where(u =>
                u.Username.Contains(searchTerm) ||
                u.Email.Contains(searchTerm) ||
                (u.Employee != null && (
                    u.Employee.EmployeeCode.Contains(searchTerm) ||
                    u.Employee.FirstName.Contains(searchTerm) ||
                    u.Employee.LastName.Contains(searchTerm))));
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Role))
        {
            var roleName = queryParameters.Role.Trim();
            filteredQuery = filteredQuery.Where(u =>
                u.UserRoles.Any(ur => ur.Role.Name == roleName));
        }

        if (queryParameters.IsActive.HasValue)
        {
            var isActive = queryParameters.IsActive.Value;
            filteredQuery = filteredQuery.Where(u => u.IsActive == isActive);
        }

        var orderedQuery = ApplySorting(
            IncludeDetails(filteredQuery),
            queryParameters.SortBy,
            queryParameters.SortOrder);

        return ToPagedResultAsync(
            filteredQuery,
            orderedQuery,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            cancellationToken);
    }

    public async Task<User?> GetByIdWithDetailsAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            return null;
        }

        return await IncludeDetails(_dbSet.AsNoTracking())
            .Where(u => u.Employee != null && !u.Employee.IsDeleted)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<User?> GetByIdWithRolesForUpdateAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            return null;
        }

        return await _dbSet
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .Include(u => u.Employee)
            .Where(u => u.Employee != null && !u.Employee.IsDeleted)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<bool> ExistsByUsernameAsync(
        string username,
        int? excludeUserId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .AnyAsync(
                u => u.Username == username && (!excludeUserId.HasValue || u.Id != excludeUserId.Value),
                cancellationToken);
    }

    public async Task<bool> ExistsByEmailAsync(
        string email,
        int? excludeUserId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .AnyAsync(
                u => u.Email == email && (!excludeUserId.HasValue || u.Id != excludeUserId.Value),
                cancellationToken);
    }

    public async Task<bool> ExistsByEmployeeIdAsync(
        int employeeId,
        int? excludeUserId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .AnyAsync(
                u => u.EmployeeId == employeeId && (!excludeUserId.HasValue || u.Id != excludeUserId.Value),
                cancellationToken);
    }

    private static IQueryable<User> IncludeDetails(IQueryable<User> query)
    {
        return query
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .Include(u => u.Employee);
    }

    private static IOrderedQueryable<User> ApplySorting(
        IQueryable<User> query,
        string? sortBy,
        string? sortOrder)
    {
        var isDescending = string.Equals(sortOrder?.Trim(), "desc", StringComparison.OrdinalIgnoreCase);
        var normalizedSortBy = sortBy?.Trim().ToLowerInvariant();

        var orderedQuery = normalizedSortBy switch
        {
            "email" => isDescending
                ? query.OrderByDescending(u => u.Email)
                : query.OrderBy(u => u.Email),
            "isactive" => isDescending
                ? query.OrderByDescending(u => u.IsActive)
                : query.OrderBy(u => u.IsActive),
            "lastloginat" => isDescending
                ? query.OrderByDescending(u => u.LastLoginAt)
                : query.OrderBy(u => u.LastLoginAt),
            "createdat" => isDescending
                ? query.OrderByDescending(u => u.CreatedAt)
                : query.OrderBy(u => u.CreatedAt),
            _ => isDescending
                ? query.OrderByDescending(u => u.Username)
                : query.OrderBy(u => u.Username)
        };

        return orderedQuery.ThenBy(u => u.Id);
    }
}
