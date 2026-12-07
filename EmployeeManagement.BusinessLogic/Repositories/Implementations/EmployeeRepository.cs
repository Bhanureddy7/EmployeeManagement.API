using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.DataAccess;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Employees;
using EmployeeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.BusinessLogic.Repositories.Implementations;

public class EmployeeRepository : GenericRepository<Employee>, IEmployeeRepository
{
    public EmployeeRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Employee>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default)
    {
        return await QueryWithDetails().ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<Employee>> GetPagedWithDetailsAsync(
        EmployeeQueryParametersDto queryParameters,
        int? scopedManagerId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(queryParameters);

        IQueryable<Employee> query = _dbSet.AsNoTracking();

        if (scopedManagerId.HasValue)
        {
            var managerId = scopedManagerId.Value;
            query = query.Where(e => e.ManagerId == managerId);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var searchTerm = queryParameters.Search.Trim();
            query = query.Where(e =>
                e.EmployeeCode.Contains(searchTerm) ||
                e.FirstName.Contains(searchTerm) ||
                e.LastName.Contains(searchTerm) ||
                e.WorkEmail.Contains(searchTerm));
        }

        if (queryParameters.DepartmentId.HasValue)
        {
            var departmentId = queryParameters.DepartmentId.Value;
            query = query.Where(e => e.DepartmentId == departmentId);
        }

        if (queryParameters.DesignationId.HasValue)
        {
            var designationId = queryParameters.DesignationId.Value;
            query = query.Where(e => e.DesignationId == designationId);
        }

        if (queryParameters.Status.HasValue)
        {
            var status = queryParameters.Status.Value;
            query = query.Where(e => e.Status == status);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var skip = (long)(queryParameters.PageNumber - 1) * queryParameters.PageSize;
        if (totalCount == 0 || skip >= totalCount)
        {
            return new PagedResult<Employee>
            {
                Items = Array.Empty<Employee>(),
                PageNumber = queryParameters.PageNumber,
                PageSize = queryParameters.PageSize,
                TotalCount = totalCount
            };
        }

        var items = await ApplySorting(
                IncludeDetails(query),
                queryParameters.SortBy,
                queryParameters.SortOrder)
            .Skip((int)skip)
            .Take(queryParameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Employee>
        {
            Items = items,
            PageNumber = queryParameters.PageNumber,
            PageSize = queryParameters.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Employee?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await QueryWithDetails()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Employee>> GetByDepartmentIdAsync(
        int departmentId,
        int? scopedManagerId = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Employee> query = QueryWithDetails()
            .Where(e => e.DepartmentId == departmentId);

        if (scopedManagerId.HasValue)
        {
            var managerId = scopedManagerId.Value;
            query = query.Where(e => e.ManagerId == managerId);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Employee>> GetDirectReportsAsync(
        int managerId,
        CancellationToken cancellationToken = default)
    {
        return await QueryWithDetails()
            .Where(e => e.ManagerId == managerId)
            .ToListAsync(cancellationToken);
    }

    private IQueryable<Employee> QueryWithDetails()
    {
        return IncludeDetails(_dbSet.AsNoTracking());
    }

    private static IQueryable<Employee> IncludeDetails(IQueryable<Employee> query)
    {
        return query
            .Include(e => e.Department)
            .Include(e => e.Designation)
            .Include(e => e.Manager);
    }

    private static IOrderedQueryable<Employee> ApplySorting(
        IQueryable<Employee> query,
        string? sortBy,
        string? sortOrder)
    {
        var isDescending = string.Equals(sortOrder?.Trim(), "desc", StringComparison.OrdinalIgnoreCase);
        var normalizedSortBy = sortBy?.Trim().ToLowerInvariant();

        var orderedQuery = normalizedSortBy switch
        {
            "firstname" => isDescending
                ? query.OrderByDescending(e => e.FirstName)
                : query.OrderBy(e => e.FirstName),
            "lastname" => isDescending
                ? query.OrderByDescending(e => e.LastName)
                : query.OrderBy(e => e.LastName),
            "dateofjoining" => isDescending
                ? query.OrderByDescending(e => e.DateOfJoining)
                : query.OrderBy(e => e.DateOfJoining),
            "createdat" => isDescending
                ? query.OrderByDescending(e => e.CreatedAt)
                : query.OrderBy(e => e.CreatedAt),
            _ => isDescending
                ? query.OrderByDescending(e => e.EmployeeCode)
                : query.OrderBy(e => e.EmployeeCode)
        };

        return orderedQuery.ThenBy(e => e.Id);
    }

    public async Task<bool> ExistsByWorkEmailAsync(
        string workEmail,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet.AnyAsync(
            e => e.WorkEmail == workEmail && (!excludeEmployeeId.HasValue || e.Id != excludeEmployeeId.Value),
            cancellationToken);
    }

    public async Task<bool> ExistsByEmployeeCodeAsync(
        string employeeCode,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet.AnyAsync(
            e => e.EmployeeCode == employeeCode && (!excludeEmployeeId.HasValue || e.Id != excludeEmployeeId.Value),
            cancellationToken);
    }

    public async Task<bool> ExistsByWorkEmailIncludingDeletedAsync(
        string workEmail,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .IgnoreQueryFilters()
            .AnyAsync(
                e => e.WorkEmail == workEmail && (!excludeEmployeeId.HasValue || e.Id != excludeEmployeeId.Value),
                cancellationToken);
    }

    public async Task<bool> ExistsByEmployeeCodeIncludingDeletedAsync(
        string employeeCode,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .IgnoreQueryFilters()
            .AnyAsync(
                e => e.EmployeeCode == employeeCode && (!excludeEmployeeId.HasValue || e.Id != excludeEmployeeId.Value),
                cancellationToken);
    }

    public override void Delete(Employee entity)
    {
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;

        if (_context.Entry(entity).State == EntityState.Detached)
        {
            _dbSet.Update(entity);
        }
    }
}
