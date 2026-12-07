using EmployeeManagement.Models.DTOs.Dashboard;

namespace EmployeeManagement.BusinessLogic.Services.Contracts;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DepartmentEmployeeCountDto>> GetDepartmentSummaryAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DesignationEmployeeCountDto>> GetDesignationSummaryAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RecentEmployeeDto>> GetRecentHiresAsync(int count = 5, CancellationToken cancellationToken = default);

    Task<ManagerDashboardDto> GetManagerDashboardAsync(
        int userId,
        int recentCount = 5,
        CancellationToken cancellationToken = default);

    Task<EmployeeDashboardDto> GetEmployeeDashboardAsync(
        int userId,
        CancellationToken cancellationToken = default);
}
