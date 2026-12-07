using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.DataAccess;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Leaves;
using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.BusinessLogic.Repositories.Implementations;

public class LeaveRequestRepository : GenericRepository<LeaveRequest>, ILeaveRequestRepository
{
    public LeaveRequestRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<LeaveRequest> CreateAsync(
        LeaveRequest leaveRequest,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(leaveRequest);

        await _dbSet.AddAsync(leaveRequest, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetByIdWithDetailsAsync(
            leaveRequest.Id,
            includeDeletedEmployees: true,
            cancellationToken) ?? leaveRequest;
    }

    public async Task<LeaveRequest?> GetByIdWithDetailsAsync(
        int id,
        bool includeDeletedEmployees = false,
        CancellationToken cancellationToken = default)
    {
        var query = BuildBaseReadQuery(includeDeletedEmployees);

        return await IncludeDetails(query)
            .FirstOrDefaultAsync(lr => lr.Id == id, cancellationToken);
    }

    public async Task<LeaveRequest?> GetByIdForUpdateAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        // IgnoreQueryFilters ensures soft-deleted Employee navigations still load for service-layer state checks,
        // while keeping change tracking active so EF Core enforces RowVersion concurrency on save.
        return await IncludeDetails(_dbSet.IgnoreQueryFilters())
            .FirstOrDefaultAsync(lr => lr.Id == id, cancellationToken);
    }

    public Task<PagedResult<LeaveRequest>> GetPagedByEmployeeIdAsync(
        int employeeId,
        LeaveQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(queryParameters);

        var scopedQuery = BuildBaseReadQuery(includeDeletedEmployees: false)
            .Where(lr => lr.EmployeeId == employeeId);

        return GetPagedScopedAsync(scopedQuery, queryParameters, cancellationToken);
    }

    public Task<PagedResult<LeaveRequest>> GetPagedByManagerIdAsync(
        int managerEmployeeId,
        LeaveQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(queryParameters);

        var scopedQuery = BuildBaseReadQuery(includeDeletedEmployees: false)
            .Where(lr => lr.Employee.ManagerId == managerEmployeeId);

        return GetPagedScopedAsync(scopedQuery, queryParameters, cancellationToken);
    }

    public Task<PagedResult<LeaveRequest>> GetPagedCompanyWideAsync(
        LeaveQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(queryParameters);

        var query = BuildBaseReadQuery(includeDeletedEmployees: true);

        return GetPagedScopedAsync(query, queryParameters, cancellationToken);
    }

    public async Task<LeaveSummaryDto> GetCompanySummaryAsync(
        DateTime todayUtcDate,
        CancellationToken cancellationToken = default)
    {
        var today = todayUtcDate.Date;

        var statusCounts = await BuildBaseReadQuery(includeDeletedEmployees: true)
            .GroupBy(lr => lr.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var activeOnLeave = await BuildBaseReadQuery(includeDeletedEmployees: false)
            .Where(lr =>
                lr.Status == LeaveStatus.Approved &&
                lr.StartDate <= today &&
                lr.EndDate >= today)
            .Select(lr => lr.EmployeeId)
            .Distinct()
            .CountAsync(cancellationToken);

        var pending = 0;
        var approved = 0;
        var rejected = 0;
        var cancelled = 0;

        foreach (var entry in statusCounts)
        {
            switch (entry.Status)
            {
                case LeaveStatus.Pending:
                    pending = entry.Count;
                    break;
                case LeaveStatus.Approved:
                    approved = entry.Count;
                    break;
                case LeaveStatus.Rejected:
                    rejected = entry.Count;
                    break;
                case LeaveStatus.Cancelled:
                    cancelled = entry.Count;
                    break;
            }
        }

        return new LeaveSummaryDto
        {
            Total = pending + approved + rejected + cancelled,
            Pending = pending,
            Approved = approved,
            Rejected = rejected,
            Cancelled = cancelled,
            ActiveOnLeave = activeOnLeave
        };
    }

    public async Task<bool> HasOverlappingLeaveAsync(
        int employeeId,
        DateTime startDate,
        DateTime endDate,
        int? excludeLeaveRequestId = null,
        CancellationToken cancellationToken = default)
    {
        return await HasOverlappingLeaveCoreAsync(
            employeeId,
            startDate,
            endDate,
            includePending: true,
            excludeLeaveRequestId,
            cancellationToken);
    }

    public async Task<bool> HasOverlappingApprovedLeaveAsync(
        int employeeId,
        DateTime startDate,
        DateTime endDate,
        int? excludeLeaveRequestId = null,
        CancellationToken cancellationToken = default)
    {
        return await HasOverlappingLeaveCoreAsync(
            employeeId,
            startDate,
            endDate,
            includePending: false,
            excludeLeaveRequestId,
            cancellationToken);
    }

    private async Task<bool> HasOverlappingLeaveCoreAsync(
        int employeeId,
        DateTime startDate,
        DateTime endDate,
        bool includePending,
        int? excludeLeaveRequestId,
        CancellationToken cancellationToken)
    {
        var requestedStart = startDate.Date;
        var requestedEnd = endDate.Date;

        return await _dbSet
            .AsNoTracking()
            .AnyAsync(
                lr =>
                    lr.EmployeeId == employeeId &&
                    (lr.Status == LeaveStatus.Approved || (includePending && lr.Status == LeaveStatus.Pending)) &&
                    lr.StartDate <= requestedEnd &&
                    lr.EndDate >= requestedStart &&
                    (!excludeLeaveRequestId.HasValue || lr.Id != excludeLeaveRequestId.Value),
                cancellationToken);
    }

    public async Task UpdateAndSaveAsync(
        LeaveRequest leaveRequest,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(leaveRequest);

        Update(leaveRequest);
        await SaveChangesAsync(cancellationToken);
    }

    private IQueryable<LeaveRequest> BuildBaseReadQuery(bool includeDeletedEmployees)
    {
        if (includeDeletedEmployees)
        {
            // Only Employee carries a global soft-delete query filter in this DbContext;
            // IgnoreQueryFilters keeps historical HR/Admin leave records intact when employees are soft-deleted.
            return _dbSet.AsNoTracking().IgnoreQueryFilters();
        }

        return _dbSet
            .AsNoTracking()
            .Where(lr => !lr.Employee.IsDeleted);
    }

    private static Task<PagedResult<LeaveRequest>> GetPagedScopedAsync(
        IQueryable<LeaveRequest> baseQuery,
        LeaveQueryParametersDto queryParameters,
        CancellationToken cancellationToken)
    {
        var filteredQuery = ApplyFilters(baseQuery, queryParameters);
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

    private static IQueryable<LeaveRequest> ApplyFilters(
        IQueryable<LeaveRequest> query,
        LeaveQueryParametersDto queryParameters)
    {
        if (queryParameters.Status.HasValue)
        {
            var status = queryParameters.Status.Value;
            query = query.Where(lr => lr.Status == status);
        }

        if (queryParameters.LeaveType.HasValue)
        {
            var leaveType = queryParameters.LeaveType.Value;
            query = query.Where(lr => lr.LeaveType == leaveType);
        }

        if (queryParameters.DepartmentId.HasValue)
        {
            var departmentId = queryParameters.DepartmentId.Value;
            query = query.Where(lr => lr.Employee.DepartmentId == departmentId);
        }

        if (queryParameters.FromDate.HasValue)
        {
            var fromDate = queryParameters.FromDate.Value.Date;
            query = query.Where(lr => lr.EndDate >= fromDate);
        }

        if (queryParameters.ToDate.HasValue)
        {
            var toDate = queryParameters.ToDate.Value.Date;
            query = query.Where(lr => lr.StartDate <= toDate);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var searchTerm = queryParameters.Search.Trim();
            query = query.Where(lr =>
                lr.Employee.EmployeeCode.Contains(searchTerm) ||
                lr.Employee.FirstName.Contains(searchTerm) ||
                lr.Employee.LastName.Contains(searchTerm) ||
                (lr.Employee.FirstName + " " + lr.Employee.LastName).Contains(searchTerm));
        }

        return query;
    }

    private static IQueryable<LeaveRequest> IncludeDetails(IQueryable<LeaveRequest> query)
    {
        return query
            .Include(lr => lr.Employee)
                .ThenInclude(e => e.Department)
            .Include(lr => lr.Employee)
                .ThenInclude(e => e.Designation)
            .Include(lr => lr.Reviewer);
    }

    private static IOrderedQueryable<LeaveRequest> ApplySorting(
        IQueryable<LeaveRequest> query,
        string? sortBy,
        string? sortOrder)
    {
        var effectiveSortOrder = string.IsNullOrWhiteSpace(sortOrder)
            ? LeaveQueryParametersDto.DefaultSortOrder
            : sortOrder.Trim();

        var isDescending = string.Equals(effectiveSortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        var normalizedSortBy = sortBy?.Trim().ToLowerInvariant();

        var orderedQuery = normalizedSortBy switch
        {
            "startdate" => isDescending
                ? query.OrderByDescending(lr => lr.StartDate)
                : query.OrderBy(lr => lr.StartDate),
            "enddate" => isDescending
                ? query.OrderByDescending(lr => lr.EndDate)
                : query.OrderBy(lr => lr.EndDate),
            "totaldays" => isDescending
                ? query.OrderByDescending(lr => lr.TotalDays)
                : query.OrderBy(lr => lr.TotalDays),
            "status" => isDescending
                ? query.OrderByDescending(lr => lr.Status)
                : query.OrderBy(lr => lr.Status),
            "createdat" => isDescending
                ? query.OrderByDescending(lr => lr.CreatedAt)
                : query.OrderBy(lr => lr.CreatedAt),
            _ => isDescending
                ? query.OrderByDescending(lr => lr.AppliedAt)
                : query.OrderBy(lr => lr.AppliedAt)
        };

        return orderedQuery.ThenBy(lr => lr.Id);
    }
}
