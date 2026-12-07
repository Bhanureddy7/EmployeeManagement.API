using System.Transactions;
using EmployeeManagement.BusinessLogic.Exceptions;
using EmployeeManagement.BusinessLogic.Helpers;
using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.BusinessLogic.Repositories.Implementations;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.BusinessLogic.Services.Implementations;

public class AttendanceService : IAttendanceService
{
    public const int DefaultPageNumber = 1;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;
    public const int MaxRemarksLength = 500;
    public const int FullDayMinimumMinutes = 240;

    private const int SqlDeadlockErrorNumber = 1205;
    private const string WindowsIndiaTimeZoneId = "India Standard Time";
    private const string IanaIndiaTimeZoneId = "Asia/Kolkata";

    private static readonly IReadOnlyList<string> AllowedSortOrders =
    [
        "asc",
        "desc"
    ];

    private static readonly TimeZoneInfo IndiaTimeZone = ResolveIndiaTimeZone();

    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;

    public AttendanceService(
        IAttendanceRepository attendanceRepository,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository)
    {
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
    }

    public async Task<Attendance> CheckInAsync(
        int userId,
        string? remarks = null,
        CancellationToken cancellationToken = default)
    {
        var user = await GetActiveUserWithRolesAsync(userId, cancellationToken);
        EnsureAnyAttendanceRole(user, "You do not have permission to check in.");

        var employee = await ResolveRequiredEmployeeAsync(user, cancellationToken);
        if (employee.Status != EmployeeStatus.Active && employee.Status != EmployeeStatus.OnLeave)
        {
            throw new BadRequestException("Inactive or terminated employees cannot check in.");
        }

        var normalizedRemarks = NormalizeRemarks(remarks);
        var utcNow = DateTime.UtcNow;
        var attendanceDate = GetKolkataLocalDate(utcNow);

        var attendance = new Attendance
        {
            EmployeeId = employee.Id,
            AttendanceDate = attendanceDate,
            CheckInAt = utcNow,
            CheckOutAt = null,
            TotalWorkingMinutes = null,
            Status = AttendanceStatus.Present,
            Remarks = normalizedRemarks
        };

        try
        {
            using var transaction = CreateSerializableScope();

            var alreadyCheckedIn = await _attendanceRepository.ExistsByEmployeeAndDateAsync(
                employee.Id,
                attendanceDate,
                excludeAttendanceId: null,
                cancellationToken);

            if (alreadyCheckedIn)
            {
                throw new ConflictException("You have already checked in for today.");
            }

            var created = await _attendanceRepository.CreateAsync(attendance, cancellationToken);
            transaction.Complete();

            return created;
        }
        catch (DbUpdateException ex) when (SqlExceptionHelper.TryGetSqlUniqueViolation(ex, out _))
        {
            throw new ConflictException("You have already checked in for today.");
        }
        catch (Exception ex) when (IsSqlDeadlock(ex))
        {
            throw new ConflictException(
                "A concurrent check-in request was detected. Please refresh and try again.");
        }
    }

    public async Task<Attendance> CheckOutAsync(
        int userId,
        string? remarks = null,
        CancellationToken cancellationToken = default)
    {
        var user = await GetActiveUserWithRolesAsync(userId, cancellationToken);
        EnsureAnyAttendanceRole(user, "You do not have permission to check out.");

        var employee = await ResolveRequiredEmployeeAsync(user, cancellationToken);
        if (employee.Status != EmployeeStatus.Active && employee.Status != EmployeeStatus.OnLeave)
        {
            throw new BadRequestException("Inactive or terminated employees cannot check out.");
        }

        var normalizedRemarks = NormalizeRemarks(remarks);
        var utcNow = DateTime.UtcNow;
        var attendanceDate = GetKolkataLocalDate(utcNow);

        var attendance = await _attendanceRepository.GetByEmployeeAndDateForUpdateAsync(
            employee.Id,
            attendanceDate,
            cancellationToken);

        if (attendance is null || !attendance.CheckInAt.HasValue)
        {
            throw new BadRequestException("Cannot check out because no check-in record exists for today.");
        }

        if (attendance.CheckOutAt.HasValue)
        {
            throw new ConflictException("You have already checked out for today.");
        }

        var checkInUtc = DateTime.SpecifyKind(attendance.CheckInAt.Value, DateTimeKind.Utc);
        if (utcNow <= checkInUtc)
        {
            throw new BadRequestException("Check-out time must be later than check-in time.");
        }

        var elapsedWholeMinutes = (int)(utcNow - checkInUtc).TotalMinutes;
        attendance.CheckOutAt = utcNow;
        attendance.TotalWorkingMinutes = elapsedWholeMinutes;
        attendance.Status = elapsedWholeMinutes >= FullDayMinimumMinutes
            ? AttendanceStatus.Present
            : AttendanceStatus.HalfDay;

        if (normalizedRemarks is not null)
        {
            attendance.Remarks = normalizedRemarks;
        }

        await SaveWithConcurrencyHandlingAsync(attendance, cancellationToken);

        return await _attendanceRepository.GetByIdWithDetailsAsync(
            attendance.Id,
            includeDeletedEmployees: true,
            cancellationToken) ?? attendance;
    }

    public async Task<PagedResult<Attendance>> GetMyAttendanceAsync(
        int userId,
        int pageNumber = DefaultPageNumber,
        int pageSize = DefaultPageSize,
        AttendanceStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? sortBy = null,
        string? sortOrder = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = ValidateAndNormalizeQuery(
            pageNumber,
            pageSize,
            status,
            fromDate,
            toDate,
            departmentId: null,
            search: null,
            sortBy,
            sortOrder);

        var user = await GetActiveUserWithRolesAsync(userId, cancellationToken);
        EnsureAnyAttendanceRole(user, "You do not have permission to view attendance records.");

        var employee = await ResolveRequiredEmployeeAsync(user, cancellationToken);

        return await _attendanceRepository.GetPagedByEmployeeIdAsync(
            employee.Id,
            normalized.PageNumber,
            normalized.PageSize,
            normalized.Status,
            normalized.FromDate,
            normalized.ToDate,
            normalized.SortBy,
            normalized.SortOrder,
            cancellationToken);
    }

    public async Task<PagedResult<Attendance>> GetTeamAttendanceAsync(
        int userId,
        int pageNumber = DefaultPageNumber,
        int pageSize = DefaultPageSize,
        AttendanceStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? departmentId = null,
        string? search = null,
        string? sortBy = null,
        string? sortOrder = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = ValidateAndNormalizeQuery(
            pageNumber,
            pageSize,
            status,
            fromDate,
            toDate,
            departmentId,
            search,
            sortBy,
            sortOrder);

        var user = await GetActiveUserWithRolesAsync(userId, cancellationToken);
        if (!HasRole(user, "Manager") && !HasRole(user, "Admin"))
        {
            throw new ForbiddenException("Only Managers and Admins can access team attendance records.");
        }

        var employee = await ResolveRequiredEmployeeAsync(user, cancellationToken);

        return await _attendanceRepository.GetPagedByManagerIdAsync(
            employee.Id,
            normalized.PageNumber,
            normalized.PageSize,
            normalized.Status,
            normalized.FromDate,
            normalized.ToDate,
            normalized.DepartmentId,
            normalized.Search,
            normalized.SortBy,
            normalized.SortOrder,
            cancellationToken);
    }

    public async Task<PagedResult<Attendance>> GetCompanyAttendanceAsync(
        int userId,
        int pageNumber = DefaultPageNumber,
        int pageSize = DefaultPageSize,
        AttendanceStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? departmentId = null,
        string? search = null,
        string? sortBy = null,
        string? sortOrder = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = ValidateAndNormalizeQuery(
            pageNumber,
            pageSize,
            status,
            fromDate,
            toDate,
            departmentId,
            search,
            sortBy,
            sortOrder);

        var user = await GetActiveUserWithRolesAsync(userId, cancellationToken);
        if (!HasRole(user, "Admin") && !HasRole(user, "HR"))
        {
            throw new ForbiddenException("Only Admin and HR users can access company-wide attendance records.");
        }

        return await _attendanceRepository.GetPagedCompanyWideAsync(
            normalized.PageNumber,
            normalized.PageSize,
            normalized.Status,
            normalized.FromDate,
            normalized.ToDate,
            normalized.DepartmentId,
            normalized.Search,
            normalized.SortBy,
            normalized.SortOrder,
            cancellationToken);
    }

    public async Task<Attendance> GetAttendanceByIdAsync(
        int userId,
        int attendanceId,
        CancellationToken cancellationToken = default)
    {
        if (attendanceId <= 0)
        {
            throw new NotFoundException($"Attendance record with ID {attendanceId} was not found.");
        }

        var user = await GetActiveUserWithRolesAsync(userId, cancellationToken);
        EnsureAnyAttendanceRole(user, "You do not have permission to view attendance records.");

        var hasCompanyWideAccess = HasRole(user, "Admin") || HasRole(user, "HR");
        var isManager = HasRole(user, "Manager");

        var attendance = await _attendanceRepository.GetByIdWithDetailsAsync(
            attendanceId,
            includeDeletedEmployees: hasCompanyWideAccess,
            cancellationToken);

        if (attendance is null)
        {
            throw new NotFoundException($"Attendance record with ID {attendanceId} was not found.");
        }

        if (hasCompanyWideAccess)
        {
            return attendance;
        }

        if (user.EmployeeId <= 0 || attendance.Employee is null || attendance.Employee.IsDeleted)
        {
            throw new NotFoundException($"Attendance record with ID {attendanceId} was not found.");
        }

        var isOwner = attendance.EmployeeId == user.EmployeeId;
        var isDirectManager = isManager && attendance.Employee.ManagerId == user.EmployeeId;

        if (!isOwner && !isDirectManager)
        {
            throw new NotFoundException($"Attendance record with ID {attendanceId} was not found.");
        }

        return attendance;
    }

    public async Task<(int Total, int Present, int HalfDay, int Absent, int MarkedPresentForDate)> GetAttendanceSummaryAsync(
        int userId,
        DateTime? date = null,
        CancellationToken cancellationToken = default)
    {
        var user = await GetActiveUserWithRolesAsync(userId, cancellationToken);
        if (!HasRole(user, "Admin") && !HasRole(user, "HR"))
        {
            throw new ForbiddenException("Only Admin and HR users can access attendance summary statistics.");
        }

        var targetDate = date.HasValue
            ? date.Value.Date
            : GetKolkataLocalDate(DateTime.UtcNow);

        return await _attendanceRepository.GetCompanySummaryAsync(targetDate, cancellationToken);
    }

    private async Task SaveWithConcurrencyHandlingAsync(
        Attendance attendance,
        CancellationToken cancellationToken)
    {
        try
        {
            await _attendanceRepository.UpdateAndSaveAsync(attendance, cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "This attendance record was already modified. Please refresh and try again.");
        }
        catch (Exception ex) when (IsSqlDeadlock(ex))
        {
            throw new ConflictException(
                "This attendance record could not be updated due to a concurrent update. Please refresh and try again.");
        }
    }

    private async Task<User> GetActiveUserWithRolesAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetActiveByIdWithRolesAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new UnauthorizedException("User account is inactive or no longer exists.");
        }

        return user;
    }

    private async Task<Employee> ResolveRequiredEmployeeAsync(User user, CancellationToken cancellationToken)
    {
        if (user.EmployeeId <= 0)
        {
            throw new BadRequestException("Your user account is not linked to an employee record.");
        }

        var employee = await _employeeRepository.GetByIdAsync(user.EmployeeId, cancellationToken);
        if (employee is null || employee.IsDeleted)
        {
            throw new BadRequestException("Your linked employee record is inactive or no longer exists.");
        }

        return employee;
    }

    private static void EnsureAnyAttendanceRole(User user, string message)
    {
        if (!HasRole(user, "Admin") &&
            !HasRole(user, "HR") &&
            !HasRole(user, "Manager") &&
            !HasRole(user, "Employee"))
        {
            throw new ForbiddenException(message);
        }
    }

    private static bool HasRole(User user, string roleName)
    {
        return (user.UserRoles ?? Enumerable.Empty<UserRole>())
            .Any(ur =>
                ur?.Role is not null &&
                string.Equals(ur.Role.Name?.Trim(), roleName, StringComparison.OrdinalIgnoreCase));
    }

    private static string? NormalizeRemarks(string? remarks)
    {
        if (string.IsNullOrWhiteSpace(remarks))
        {
            return null;
        }

        var trimmed = remarks.Trim();
        if (trimmed.Length > MaxRemarksLength)
        {
            throw new BadRequestException($"Remarks cannot exceed {MaxRemarksLength} characters.");
        }

        return trimmed;
    }

    private static NormalizedQuery ValidateAndNormalizeQuery(
        int pageNumber,
        int pageSize,
        AttendanceStatus? status,
        DateTime? fromDate,
        DateTime? toDate,
        int? departmentId,
        string? search,
        string? sortBy,
        string? sortOrder)
    {
        if (pageNumber < 1)
        {
            throw new BadRequestException("PageNumber must be greater than or equal to 1.");
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new BadRequestException($"PageSize must be between 1 and {MaxPageSize}.");
        }

        if (departmentId.HasValue && departmentId.Value < 1)
        {
            throw new BadRequestException("DepartmentId must be a valid positive ID.");
        }

        if (status.HasValue && !Enum.IsDefined(typeof(AttendanceStatus), status.Value))
        {
            throw new BadRequestException("Invalid attendance status value.");
        }

        var normalizedFromDate = fromDate?.Date;
        var normalizedToDate = toDate?.Date;
        if (normalizedFromDate.HasValue &&
            normalizedToDate.HasValue &&
            normalizedToDate.Value < normalizedFromDate.Value)
        {
            throw new BadRequestException("ToDate cannot be earlier than FromDate.");
        }

        var effectiveSortBy = string.IsNullOrWhiteSpace(sortBy)
            ? AttendanceRepository.DefaultSortBy
            : sortBy.Trim();

        if (!AttendanceRepository.AllowedSortFields.Contains(effectiveSortBy, StringComparer.OrdinalIgnoreCase))
        {
            throw new BadRequestException(
                $"SortBy must be one of the following values: {string.Join(", ", AttendanceRepository.AllowedSortFields)}.");
        }

        var effectiveSortOrder = string.IsNullOrWhiteSpace(sortOrder)
            ? AttendanceRepository.DefaultSortOrder
            : sortOrder.Trim().ToLowerInvariant();

        if (!AllowedSortOrders.Contains(effectiveSortOrder, StringComparer.OrdinalIgnoreCase))
        {
            throw new BadRequestException(
                $"SortOrder must be one of the following values: {string.Join(", ", AllowedSortOrders)}.");
        }

        return new NormalizedQuery(
            pageNumber,
            pageSize,
            status,
            normalizedFromDate,
            normalizedToDate,
            departmentId,
            string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
            effectiveSortBy,
            effectiveSortOrder);
    }

    private static TimeZoneInfo ResolveIndiaTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(IanaIndiaTimeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(WindowsIndiaTimeZoneId);
        }
    }

    private static DateTime GetKolkataLocalDate(DateTime utcTimestamp)
    {
        var normalizedUtc = DateTime.SpecifyKind(utcTimestamp, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(normalizedUtc, IndiaTimeZone).Date;
    }

    private static TransactionScope CreateSerializableScope()
    {
        return new TransactionScope(
            TransactionScopeOption.Required,
            new TransactionOptions { IsolationLevel = IsolationLevel.Serializable },
            TransactionScopeAsyncFlowOption.Enabled);
    }

    private static bool IsSqlDeadlock(Exception exception)
    {
        var current = exception;
        while (current is not null)
        {
            if (current is SqlException sqlException && sqlException.Number == SqlDeadlockErrorNumber)
            {
                return true;
            }

            current = current.InnerException;
        }

        return false;
    }

    private sealed record NormalizedQuery(
        int PageNumber,
        int PageSize,
        AttendanceStatus? Status,
        DateTime? FromDate,
        DateTime? ToDate,
        int? DepartmentId,
        string? Search,
        string SortBy,
        string SortOrder);
}
