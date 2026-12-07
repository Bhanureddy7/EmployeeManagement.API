using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;

namespace EmployeeManagement.BusinessLogic.Repositories.Contracts;

public interface IAttendanceRepository : IGenericRepository<Attendance>
{
    Task<Attendance> CreateAsync(Attendance attendance, CancellationToken cancellationToken = default);

    Task<Attendance?> GetByIdWithDetailsAsync(
        int id,
        bool includeDeletedEmployees = false,
        CancellationToken cancellationToken = default);

    Task<Attendance?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default);

    Task<Attendance?> GetByEmployeeAndDateForUpdateAsync(
        int employeeId,
        DateTime attendanceDate,
        CancellationToken cancellationToken = default);

    Task<PagedResult<Attendance>> GetPagedByEmployeeIdAsync(
        int employeeId,
        int pageNumber = 1,
        int pageSize = 10,
        AttendanceStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? sortBy = null,
        string? sortOrder = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<Attendance>> GetPagedByManagerIdAsync(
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
        CancellationToken cancellationToken = default);

    Task<PagedResult<Attendance>> GetPagedCompanyWideAsync(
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

    Task<bool> ExistsByEmployeeAndDateAsync(
        int employeeId,
        DateTime attendanceDate,
        int? excludeAttendanceId = null,
        CancellationToken cancellationToken = default);

    Task<(int Total, int Present, int HalfDay, int Absent, int MarkedPresentForDate)> GetCompanySummaryAsync(
        DateTime date,
        CancellationToken cancellationToken = default);

    Task UpdateAndSaveAsync(Attendance attendance, CancellationToken cancellationToken = default);
}
