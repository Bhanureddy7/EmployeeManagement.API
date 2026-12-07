using EmployeeManagement.BusinessLogic.Exceptions;
using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Dashboard;
using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Services.Implementations;

public class DashboardService : IDashboardService
{
    public const int DefaultRecentHiresCount = 5;
    public const int MaxRecentHiresCount = 50;

    private readonly IDashboardRepository _dashboardRepository;
    private readonly IUserRepository _userRepository;

    public DashboardService(
        IDashboardRepository dashboardRepository,
        IUserRepository userRepository)
    {
        _dashboardRepository = dashboardRepository;
        _userRepository = userRepository;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        return await _dashboardRepository.GetSummaryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DepartmentEmployeeCountDto>> GetDepartmentSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dashboardRepository.GetDepartmentSummaryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DesignationEmployeeCountDto>> GetDesignationSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dashboardRepository.GetDesignationSummaryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RecentEmployeeDto>> GetRecentHiresAsync(
        int count = DefaultRecentHiresCount,
        CancellationToken cancellationToken = default)
    {
        ValidateRecentCount(count);
        return await _dashboardRepository.GetRecentHiresAsync(count, cancellationToken);
    }

    public async Task<ManagerDashboardDto> GetManagerDashboardAsync(
        int userId,
        int recentCount = DefaultRecentHiresCount,
        CancellationToken cancellationToken = default)
    {
        ValidateRecentCount(recentCount);

        var user = await GetActiveUserAsync(userId, cancellationToken);
        if (user.EmployeeId <= 0)
        {
            return new ManagerDashboardDto { HasLinkedEmployee = false };
        }

        return await _dashboardRepository.GetManagerDashboardAsync(
            user.EmployeeId,
            recentCount,
            cancellationToken);
    }

    public async Task<EmployeeDashboardDto> GetEmployeeDashboardAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetActiveUserAsync(userId, cancellationToken);
        if (user.EmployeeId <= 0)
        {
            return new EmployeeDashboardDto { HasLinkedEmployee = false };
        }

        return await _dashboardRepository.GetEmployeeDashboardAsync(
            user.EmployeeId,
            cancellationToken);
    }

    private async Task<User> GetActiveUserAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetActiveByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new UnauthorizedException("User account is inactive or no longer exists.");
        }

        return user;
    }

    private static void ValidateRecentCount(int count)
    {
        if (count < 1 || count > MaxRecentHiresCount)
        {
            throw new BadRequestException($"Count must be between 1 and {MaxRecentHiresCount}.");
        }
    }
}
