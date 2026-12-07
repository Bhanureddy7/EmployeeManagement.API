using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.DataAccess;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Designations;
using EmployeeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.BusinessLogic.Repositories.Implementations;

public class DesignationRepository : GenericRepository<Designation>, IDesignationRepository
{
    public DesignationRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<PagedResult<Designation>> GetPagedAsync(
        DesignationQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(queryParameters);

        IQueryable<Designation> query = _dbSet.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var searchTerm = queryParameters.Search.Trim();
            query = query.Where(d =>
                d.Title.Contains(searchTerm) ||
                d.Code.Contains(searchTerm));
        }

        if (queryParameters.IsActive.HasValue)
        {
            var isActive = queryParameters.IsActive.Value;
            query = query.Where(d => d.IsActive == isActive);
        }

        var orderedQuery = query
            .OrderBy(d => d.Title)
            .ThenBy(d => d.Id);

        return await ToPagedResultAsync(
            query,
            orderedQuery,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            cancellationToken);
    }

    public async Task<IReadOnlyList<Designation>> GetActiveDesignationsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(d => d.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<Designation?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Code == code, cancellationToken);
    }

    public async Task<bool> ExistsByTitleAsync(
        string title,
        int? excludeDesignationId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet.AnyAsync(
            d => d.Title == title && (!excludeDesignationId.HasValue || d.Id != excludeDesignationId.Value),
            cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(
        string code,
        int? excludeDesignationId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet.AnyAsync(
            d => d.Code == code && (!excludeDesignationId.HasValue || d.Id != excludeDesignationId.Value),
            cancellationToken);
    }
}
