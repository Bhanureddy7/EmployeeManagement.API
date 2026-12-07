using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Leaves;
using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Repositories.Contracts;

public interface ILeaveRequestRepository : IGenericRepository<LeaveRequest>
{
    Task<LeaveRequest> CreateAsync(LeaveRequest leaveRequest, CancellationToken cancellationToken = default);

    Task<LeaveRequest?> GetByIdWithDetailsAsync(
        int id,
        bool includeDeletedEmployees = false,
        CancellationToken cancellationToken = default);

    Task<LeaveRequest?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default);

    Task<PagedResult<LeaveRequest>> GetPagedByEmployeeIdAsync(
        int employeeId,
        LeaveQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default);

    Task<PagedResult<LeaveRequest>> GetPagedByManagerIdAsync(
        int managerEmployeeId,
        LeaveQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default);

    Task<PagedResult<LeaveRequest>> GetPagedCompanyWideAsync(
        LeaveQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default);

    Task<LeaveSummaryDto> GetCompanySummaryAsync(
        DateTime todayUtcDate,
        CancellationToken cancellationToken = default);

    Task<bool> HasOverlappingLeaveAsync(
        int employeeId,
        DateTime startDate,
        DateTime endDate,
        int? excludeLeaveRequestId = null,
        CancellationToken cancellationToken = default);

    Task<bool> HasOverlappingApprovedLeaveAsync(
        int employeeId,
        DateTime startDate,
        DateTime endDate,
        int? excludeLeaveRequestId = null,
        CancellationToken cancellationToken = default);

    Task UpdateAndSaveAsync(LeaveRequest leaveRequest, CancellationToken cancellationToken = default);
}
