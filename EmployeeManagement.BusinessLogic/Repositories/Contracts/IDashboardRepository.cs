using EmployeeManagement.Models.DTOs.Dashboard;

namespace EmployeeManagement.BusinessLogic.Repositories.Contracts;

public interface IDashboardRepository
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DepartmentEmployeeCountDto>> GetDepartmentSummaryAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DesignationEmployeeCountDto>> GetDesignationSummaryAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RecentEmployeeDto>> GetRecentHiresAsync(int count, CancellationToken cancellationToken = default);

    Task<ManagerDashboardDto> GetManagerDashboardAsync(
        int managerEmployeeId,
        int recentCount = 5,
        CancellationToken cancellationToken = default);

    Task<EmployeeDashboardDto> GetEmployeeDashboardAsync(
        int employeeId,
        CancellationToken cancellationToken = default);
}
