using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.DataAccess;
using EmployeeManagement.Models.DTOs.Dashboard;
using EmployeeManagement.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.BusinessLogic.Repositories.Implementations;

public class DashboardRepository : IDashboardRepository
{
    private const int NewJoinersWindowDays = 30;
    private readonly AppDbContext _context;

    public DashboardRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var newJoinerCutoffDate = DateTime.UtcNow.Date.AddDays(-NewJoinersWindowDays);

        var statusCounts = await _context.Employees
            .AsNoTracking()
            .Where(e => !e.IsDeleted)
            .GroupBy(e => e.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var newJoinersCount = await _context.Employees
            .AsNoTracking()
            .Where(e => !e.IsDeleted && e.DateOfJoining >= newJoinerCutoffDate)
            .CountAsync(cancellationToken);

        var totalDepartments = await _context.Departments
            .AsNoTracking()
            .CountAsync(cancellationToken);

        var totalDesignations = await _context.Designations
            .AsNoTracking()
            .CountAsync(cancellationToken);

        var (active, inactive, onLeave, terminated) = ExtractStatusCounts(
            statusCounts.Select(x => (x.Status, x.Count)));

        return new DashboardSummaryDto
        {
            TotalEmployees = statusCounts.Sum(x => x.Count),
            ActiveEmployees = active,
            InactiveEmployees = inactive,
            OnLeaveEmployees = onLeave,
            TerminatedEmployees = terminated,
            NewJoinersCount = newJoinersCount,
            TotalDepartments = totalDepartments,
            TotalDesignations = totalDesignations
        };
    }

    public async Task<IReadOnlyList<DepartmentEmployeeCountDto>> GetDepartmentSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentEmployeeCountDto
            {
                DepartmentId = d.Id,
                DepartmentName = d.Name,
                EmployeeCount = _context.Employees.Count(e => !e.IsDeleted && e.DepartmentId == d.Id)
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DesignationEmployeeCountDto>> GetDesignationSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Designations
            .AsNoTracking()
            .OrderBy(d => d.Title)
            .Select(d => new DesignationEmployeeCountDto
            {
                DesignationId = d.Id,
                DesignationTitle = d.Title,
                EmployeeCount = d.Employees.Count(e => !e.IsDeleted)
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RecentEmployeeDto>> GetRecentHiresAsync(
        int count,
        CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AsNoTracking()
            .Where(e => !e.IsDeleted)
            .OrderByDescending(e => e.DateOfJoining)
            .ThenByDescending(e => e.Id)
            .Take(count)
            .Select(e => new RecentEmployeeDto
            {
                Id = e.Id,
                EmployeeCode = e.EmployeeCode,
                EmployeeName = e.FirstName + " " + e.LastName,
                DepartmentName = e.Department.Name,
                DesignationTitle = e.Designation.Title,
                DateOfJoining = e.DateOfJoining
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ManagerDashboardDto> GetManagerDashboardAsync(
        int managerEmployeeId,
        int recentCount = 5,
        CancellationToken cancellationToken = default)
    {
        var managerExists = await _context.Employees
            .AsNoTracking()
            .AnyAsync(e => !e.IsDeleted && e.Id == managerEmployeeId, cancellationToken);

        if (!managerExists)
        {
            return new ManagerDashboardDto { HasLinkedEmployee = false };
        }

        var directReportsQuery = _context.Employees
            .AsNoTracking()
            .Where(e => !e.IsDeleted && e.ManagerId == managerEmployeeId);

        var statusCounts = await directReportsQuery
            .GroupBy(e => e.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var teamMembers = await directReportsQuery
            .OrderBy(e => e.FirstName)
            .ThenBy(e => e.LastName)
            .ThenBy(e => e.Id)
            .Select(e => new TeamMemberDto
            {
                Id = e.Id,
                EmployeeCode = e.EmployeeCode,
                EmployeeName = e.FirstName + " " + e.LastName,
                DepartmentName = e.Department.Name,
                DesignationTitle = e.Designation.Title,
                Status = e.Status,
                DateOfJoining = e.DateOfJoining
            })
            .ToListAsync(cancellationToken);

        var recentTeamJoiners = await directReportsQuery
            .OrderByDescending(e => e.DateOfJoining)
            .ThenByDescending(e => e.Id)
            .Take(recentCount)
            .Select(e => new RecentEmployeeDto
            {
                Id = e.Id,
                EmployeeCode = e.EmployeeCode,
                EmployeeName = e.FirstName + " " + e.LastName,
                DepartmentName = e.Department.Name,
                DesignationTitle = e.Designation.Title,
                DateOfJoining = e.DateOfJoining
            })
            .ToListAsync(cancellationToken);

        var (active, inactive, onLeave, terminated) = ExtractStatusCounts(
            statusCounts.Select(x => (x.Status, x.Count)));

        return new ManagerDashboardDto
        {
            HasLinkedEmployee = true,
            TeamSize = statusCounts.Sum(x => x.Count),
            ActiveTeamMembers = active,
            OnLeaveTeamMembers = onLeave,
            InactiveTeamMembers = inactive,
            TerminatedTeamMembers = terminated,
            TeamMembers = teamMembers,
            RecentTeamJoiners = recentTeamJoiners
        };
    }

    public async Task<EmployeeDashboardDto> GetEmployeeDashboardAsync(
        int employeeId,
        CancellationToken cancellationToken = default)
    {
        var employee = await _context.Employees
            .AsNoTracking()
            .Where(e => !e.IsDeleted && e.Id == employeeId)
            .Select(e => new EmployeeDashboardDto
            {
                HasLinkedEmployee = true,
                Id = e.Id,
                EmployeeCode = e.EmployeeCode,
                FirstName = e.FirstName,
                LastName = e.LastName,
                WorkEmail = e.WorkEmail,
                PhoneNumber = e.PhoneNumber,
                DepartmentName = e.Department.Name,
                DesignationTitle = e.Designation.Title,
                ManagerId = e.ManagerId,
                ManagerName = e.Manager != null ? e.Manager.FirstName + " " + e.Manager.LastName : null,
                Status = e.Status,
                DateOfJoining = e.DateOfJoining,
                DateOfBirth = e.DateOfBirth
            })
            .FirstOrDefaultAsync(cancellationToken);

        return employee ?? new EmployeeDashboardDto { HasLinkedEmployee = false };
    }

    private static (int Active, int Inactive, int OnLeave, int Terminated) ExtractStatusCounts(
        IEnumerable<(EmployeeStatus Status, int Count)> statusCounts)
    {
        var active = 0;
        var inactive = 0;
        var onLeave = 0;
        var terminated = 0;

        foreach (var (status, count) in statusCounts)
        {
            switch (status)
            {
                case EmployeeStatus.Active:
                    active = count;
                    break;
                case EmployeeStatus.Inactive:
                    inactive = count;
                    break;
                case EmployeeStatus.OnLeave:
                    onLeave = count;
                    break;
                case EmployeeStatus.Terminated:
                    terminated = count;
                    break;
            }
        }

        return (active, inactive, onLeave, terminated);
    }
}
