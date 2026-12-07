using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;

namespace EmployeeManagement.BusinessLogic.Services.Contracts;

public interface IAttendanceService
{
    Task<Attendance> CheckInAsync(
        int userId,
        string? remarks = null,
        CancellationToken cancellationToken = default);

    Task<Attendance> CheckOutAsync(
        int userId,
        string? remarks = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<Attendance>> GetMyAttendanceAsync(
        int userId,
        int pageNumber = 1,
        int pageSize = 10,
        AttendanceStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? sortBy = null,
        string? sortOrder = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<Attendance>> GetTeamAttendanceAsync(
        int userId,
        int pageNumber = 1,
        int pageSize = 10,
        AttendanceStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? departmentId = null,
        string? search = null,
        string? sortBy = null,
        string? sortOrder = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<Attendance>> GetCompanyAttendanceAsync(
        int userId,
        int pageNumber = 1,
        int pageSize = 10,
        AttendanceStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? departmentId = null,
        string? search = null,
        string? sortBy = null,
        string? sortOrder = null,
        CancellationToken cancellationToken = default);

    Task<Attendance> GetAttendanceByIdAsync(
        int userId,
        int attendanceId,
        CancellationToken cancellationToken = default);

    Task<(int Total, int Present, int HalfDay, int Absent, int MarkedPresentForDate)> GetAttendanceSummaryAsync(
        int userId,
        DateTime? date = null,
        CancellationToken cancellationToken = default);
}
