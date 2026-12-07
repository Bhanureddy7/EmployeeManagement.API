using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.DataAccess;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Departments;
using EmployeeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.BusinessLogic.Repositories.Implementations;

public class DepartmentRepository : GenericRepository<Department>, IDepartmentRepository
{
    public DepartmentRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<PagedResult<Department>> GetPagedAsync(
        DepartmentQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(queryParameters);

        IQueryable<Department> query = _dbSet.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var searchTerm = queryParameters.Search.Trim();
            query = query.Where(d =>
                d.Name.Contains(searchTerm) ||
                d.Code.Contains(searchTerm));
        }

        if (queryParameters.IsActive.HasValue)
        {
            var isActive = queryParameters.IsActive.Value;
            query = query.Where(d => d.IsActive == isActive);
        }

        var orderedQuery = query
            .OrderBy(d => d.Name)
            .ThenBy(d => d.Id);

        return await ToPagedResultAsync(
            query,
            orderedQuery,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            cancellationToken);
    }

    public async Task<IReadOnlyList<Department>> GetActiveDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(d => d.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<Department?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Code == code, cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(
        string name,
        int? excludeDepartmentId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet.AnyAsync(
            d => d.Name == name && (!excludeDepartmentId.HasValue || d.Id != excludeDepartmentId.Value),
            cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(
        string code,
        int? excludeDepartmentId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet.AnyAsync(
            d => d.Code == code && (!excludeDepartmentId.HasValue || d.Id != excludeDepartmentId.Value),
            cancellationToken);
    }
}
