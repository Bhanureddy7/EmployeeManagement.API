using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Leaves;

namespace EmployeeManagement.BusinessLogic.Services.Contracts;

public interface ILeaveService
{
    Task<LeaveRequestResponseDto> ApplyLeaveAsync(
        int userId,
        ApplyLeaveRequestDto request,
        CancellationToken cancellationToken = default);

    Task<PagedResult<LeaveRequestResponseDto>> GetMyLeavesAsync(
        int userId,
        LeaveQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<LeaveRequestResponseDto>> GetTeamLeavesAsync(
        int userId,
        LeaveQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<LeaveRequestResponseDto>> GetCompanyLeavesAsync(
        LeaveQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default);

    Task<LeaveRequestResponseDto> GetLeaveByIdAsync(
        int userId,
        int leaveId,
        CancellationToken cancellationToken = default);

    Task<LeaveRequestResponseDto> ApproveLeaveAsync(
        int userId,
        int leaveId,
        ReviewLeaveRequestDto? reviewDto = null,
        CancellationToken cancellationToken = default);

    Task<LeaveRequestResponseDto> RejectLeaveAsync(
        int userId,
        int leaveId,
        ReviewLeaveRequestDto reviewDto,
        CancellationToken cancellationToken = default);

    Task<LeaveRequestResponseDto> CancelLeaveAsync(
        int userId,
        int leaveId,
        CancellationToken cancellationToken = default);

    Task<LeaveSummaryDto> GetCompanySummaryAsync(CancellationToken cancellationToken = default);
}
