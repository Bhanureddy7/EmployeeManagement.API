using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.DataAccess;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.BusinessLogic.Repositories.Implementations;

public class AttendanceRepository : GenericRepository<Attendance>, IAttendanceRepository
{
    public const string DefaultSortBy = "attendanceDate";
    public const string DefaultSortOrder = "desc";

    public static readonly IReadOnlyList<string> AllowedSortFields =
    [
        "attendanceDate",
        "checkInAt",
        "checkOutAt",
        "totalWorkingMinutes",
        "status",
        "createdAt",
        "employeeCode"
    ];

    public AttendanceRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<Attendance> CreateAsync(
        Attendance attendance,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(attendance);

        await _dbSet.AddAsync(attendance, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetByIdWithDetailsAsync(
            attendance.Id,
            includeDeletedEmployees: true,
            cancellationToken) ?? attendance;
    }

    public async Task<Attendance?> GetByIdWithDetailsAsync(
        int id,
        bool includeDeletedEmployees = false,
        CancellationToken cancellationToken = default)
    {
        var query = BuildBaseReadQuery(includeDeletedEmployees);

        return await IncludeDetails(query)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<Attendance?> GetByIdForUpdateAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        // IgnoreQueryFilters preserves soft-deleted Employee navigations for service checks,
        // while keeping change tracking active so EF Core enforces RowVersion concurrency on save.
        return await IncludeDetails(_dbSet.IgnoreQueryFilters())
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<Attendance?> GetByEmployeeAndDateForUpdateAsync(
        int employeeId,
        DateTime attendanceDate,
        CancellationToken cancellationToken = default)
    {
        var targetDate = attendanceDate.Date;

        return await IncludeDetails(_dbSet)
            .Where(a => !a.Employee.IsDeleted)
            .FirstOrDefaultAsync(
                a => a.EmployeeId == employeeId && a.AttendanceDate == targetDate,
                cancellationToken);
    }

    public Task<PagedResult<Attendance>> GetPagedByEmployeeIdAsync(
        int employeeId,
        int pageNumber = 1,
        int pageSize = 10,
        AttendanceStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? sortBy = null,
        string? sortOrder = null,
        CancellationToken cancellationToken = default)
    {
        var scopedQuery = BuildBaseReadQuery(includeDeletedEmployees: false)
            .Where(a => a.EmployeeId == employeeId);

        return GetPagedScopedAsync(
            scopedQuery,
            pageNumber,
            pageSize,
            status,
            fromDate,
            toDate,
            departmentId: null,
            search: null,
            sortBy,
            sortOrder,
            cancellationToken);
    }

    public Task<PagedResult<Attendance>> GetPagedByManagerIdAsync(
        int managerEmployeeId,
        int pageNumber = 1,
        int pageSize = 10,
        AttendanceStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? departmentId = null,
        string? search = null,
        string? sortBy = null,
        string? sortOrder = null,
        CancellationToken cancellationToken = default)
    {
        var scopedQuery = BuildBaseReadQuery(includeDeletedEmployees: false)
            .Where(a => a.Employee.ManagerId == managerEmployeeId);

        return GetPagedScopedAsync(
            scopedQuery,
            pageNumber,
            pageSize,
            status,
            fromDate,
            toDate,
            departmentId,
            search,
            sortBy,
            sortOrder,
            cancellationToken);
    }

    public Task<PagedResult<Attendance>> GetPagedCompanyWideAsync(
        int pageNumber = 1,
        int pageSize = 10,
        AttendanceStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? departmentId = null,
        string? search = null,
        string? sortBy = null,
        string? sortOrder = null,
        CancellationToken cancellationToken = default)
    {
        var query = BuildBaseReadQuery(includeDeletedEmployees: true);

        return GetPagedScopedAsync(
            query,
            pageNumber,
            pageSize,
            status,
            fromDate,
            toDate,
            departmentId,
            search,
            sortBy,
            sortOrder,
            cancellationToken);
    }

    public async Task<bool> ExistsByEmployeeAndDateAsync(
        int employeeId,
        DateTime attendanceDate,
        int? excludeAttendanceId = null,
        CancellationToken cancellationToken = default)
    {
        var targetDate = attendanceDate.Date;

        return await _dbSet
            .AsNoTracking()
            .AnyAsync(
                a =>
                    a.EmployeeId == employeeId &&
                    a.AttendanceDate == targetDate &&
                    (!excludeAttendanceId.HasValue || a.Id != excludeAttendanceId.Value),
                cancellationToken);
    }

    public async Task<(int Total, int Present, int HalfDay, int Absent, int MarkedPresentForDate)> GetCompanySummaryAsync(
        DateTime date,
        CancellationToken cancellationToken = default)
    {
        var targetDate = date.Date;

        var statusCounts = await BuildBaseReadQuery(includeDeletedEmployees: true)
            .GroupBy(a => a.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var markedPresentForDate = await BuildBaseReadQuery(includeDeletedEmployees: false)
            .Where(a =>
                a.AttendanceDate == targetDate &&
                a.Status == AttendanceStatus.Present)
            .Select(a => a.EmployeeId)
            .Distinct()
            .CountAsync(cancellationToken);

        var present = 0;
        var halfDay = 0;
        var absent = 0;

        foreach (var entry in statusCounts)
        {
            switch (entry.Status)
            {
                case AttendanceStatus.Present:
                    present = entry.Count;
                    break;
                case AttendanceStatus.HalfDay:
                    halfDay = entry.Count;
                    break;
                case AttendanceStatus.Absent:
                    absent = entry.Count;
                    break;
            }
        }

        var total = present + halfDay + absent;
        return (total, present, halfDay, absent, markedPresentForDate);
    }

    public async Task UpdateAndSaveAsync(
        Attendance attendance,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(attendance);

        Update(attendance);
        await SaveChangesAsync(cancellationToken);
    }

    private IQueryable<Attendance> BuildBaseReadQuery(bool includeDeletedEmployees)
    {
        if (includeDeletedEmployees)
        {
            // Only Employee carries a global soft-delete query filter in AppDbContext;
            // IgnoreQueryFilters keeps historical Admin/HR attendance records visible.
            return _dbSet.AsNoTracking().IgnoreQueryFilters();
        }

        return _dbSet
            .AsNoTracking()
            .Where(a => !a.Employee.IsDeleted);
    }

    private static Task<PagedResult<Attendance>> GetPagedScopedAsync(
        IQueryable<Attendance> baseQuery,
        int pageNumber,
        int pageSize,
        AttendanceStatus? status,
        DateTime? fromDate,
        DateTime? toDate,
        int? departmentId,
        string? search,
        string? sortBy,
        string? sortOrder,
        CancellationToken cancellationToken)
    {
        var normalizedPageNumber = pageNumber < 1 ? 1 : pageNumber;
        var normalizedPageSize = Math.Clamp(pageSize, 1, 100);

        var filteredQuery = ApplyFilters(
            baseQuery,
            status,
            fromDate,
            toDate,
            departmentId,
            search);

        var orderedQuery = ApplySorting(
            IncludeDetails(filteredQuery),
            sortBy,
            sortOrder);

        return ToPagedResultAsync(
            filteredQuery,
            orderedQuery,
            normalizedPageNumber,
            normalizedPageSize,
            cancellationToken);
    }

    private static IQueryable<Attendance> ApplyFilters(
        IQueryable<Attendance> query,
        AttendanceStatus? status,
        DateTime? fromDate,
        DateTime? toDate,
        int? departmentId,
        string? search)
    {
        if (status.HasValue)
        {
            var statusValue = status.Value;
            query = query.Where(a => a.Status == statusValue);
        }

        if (fromDate.HasValue)
        {
            var startDate = fromDate.Value.Date;
            query = query.Where(a => a.AttendanceDate >= startDate);
        }

        if (toDate.HasValue)
        {
            var endDate = toDate.Value.Date;
            query = query.Where(a => a.AttendanceDate <= endDate);
        }

        if (departmentId.HasValue)
        {
            var deptId = departmentId.Value;
            query = query.Where(a => a.Employee.DepartmentId == deptId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();
            query = query.Where(a =>
                a.Employee.EmployeeCode.Contains(searchTerm) ||
                a.Employee.FirstName.Contains(searchTerm) ||
                a.Employee.LastName.Contains(searchTerm) ||
                (a.Employee.FirstName + " " + a.Employee.LastName).Contains(searchTerm));
        }

        return query;
    }

    private static IQueryable<Attendance> IncludeDetails(IQueryable<Attendance> query)
    {
        return query
            .Include(a => a.Employee)
                .ThenInclude(e => e.Department)
            .Include(a => a.Employee)
                .ThenInclude(e => e.Designation);
    }

    private static IOrderedQueryable<Attendance> ApplySorting(
        IQueryable<Attendance> query,
        string? sortBy,
        string? sortOrder)
    {
        var effectiveSortOrder = string.IsNullOrWhiteSpace(sortOrder)
            ? DefaultSortOrder
            : sortOrder.Trim();

        var isDescending = string.Equals(effectiveSortOrder, "desc", StringComparison.OrdinalIgnoreCase);

        var normalizedSortBy = sortBy?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalizedSortBy) ||
            !AllowedSortFields.Contains(normalizedSortBy, StringComparer.OrdinalIgnoreCase))
        {
            normalizedSortBy = DefaultSortBy.ToLowerInvariant();
        }

        var orderedQuery = normalizedSortBy switch
        {
            "checkinat" => isDescending
                ? query.OrderByDescending(a => a.CheckInAt)
                : query.OrderBy(a => a.CheckInAt),
            "checkoutat" => isDescending
                ? query.OrderByDescending(a => a.CheckOutAt)
                : query.OrderBy(a => a.CheckOutAt),
            "totalworkingminutes" => isDescending
                ? query.OrderByDescending(a => a.TotalWorkingMinutes)
                : query.OrderBy(a => a.TotalWorkingMinutes),
            "status" => isDescending
                ? query.OrderByDescending(a => a.Status)
                : query.OrderBy(a => a.Status),
            "createdat" => isDescending
                ? query.OrderByDescending(a => a.CreatedAt)
                : query.OrderBy(a => a.CreatedAt),
            "employeecode" => isDescending
                ? query.OrderByDescending(a => a.Employee.EmployeeCode)
                : query.OrderBy(a => a.Employee.EmployeeCode),
            _ => isDescending
                ? query.OrderByDescending(a => a.AttendanceDate)
                : query.OrderBy(a => a.AttendanceDate)
        };

        return orderedQuery.ThenBy(a => a.Id);
    }
}
