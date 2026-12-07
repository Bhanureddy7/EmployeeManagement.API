using System.Transactions;
using EmployeeManagement.BusinessLogic.Exceptions;
using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Leaves;
using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.BusinessLogic.Services.Implementations;

public class LeaveService : ILeaveService
{
    public const int DefaultPageNumber = 1;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;
    public const int MaxReasonLength = 1000;
    public const int MaxReviewerCommentsLength = 500;

    private const int SqlDeadlockErrorNumber = 1205;

    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;

    public LeaveService(
        ILeaveRequestRepository leaveRequestRepository,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
    }

    public async Task<LeaveRequestResponseDto> ApplyLeaveAsync(
        int userId,
        ApplyLeaveRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await GetActiveUserWithRolesAsync(userId, cancellationToken);
        var employee = await ResolveRequiredEmployeeAsync(user, cancellationToken);

        if (employee.Status != EmployeeStatus.Active && employee.Status != EmployeeStatus.OnLeave)
        {
            throw new BadRequestException("Inactive or terminated employees cannot apply for leave.");
        }

        if (!request.LeaveType.HasValue || !Enum.IsDefined(typeof(LeaveType), request.LeaveType.Value))
        {
            throw new BadRequestException("A valid leave type is required.");
        }

        if (!request.StartDate.HasValue)
        {
            throw new BadRequestException("Start date is required.");
        }

        if (!request.EndDate.HasValue)
        {
            throw new BadRequestException("End date is required.");
        }

        // Business date policy: compare normalized calendar dates against UTC today.
        var utcNow = DateTime.UtcNow;
        var todayUtc = utcNow.Date;
        var startDate = request.StartDate.Value.Date;
        var endDate = request.EndDate.Value.Date;

        if (startDate < todayUtc)
        {
            throw new BadRequestException("Start date cannot be earlier than today.");
        }

        if (endDate < startDate)
        {
            throw new BadRequestException("End date cannot be earlier than start date.");
        }

        var reason = request.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new BadRequestException("Reason is required.");
        }

        if (reason.Length > MaxReasonLength)
        {
            throw new BadRequestException($"Reason cannot exceed {MaxReasonLength} characters.");
        }

        // Inclusive calendar-day calculation performed exclusively on the server.
        var totalDays = (endDate - startDate).Days + 1;

        var leaveRequest = new LeaveRequest
        {
            EmployeeId = employee.Id,
            LeaveType = request.LeaveType.Value,
            StartDate = startDate,
            EndDate = endDate,
            TotalDays = totalDays,
            Reason = reason,
            Status = LeaveStatus.Pending,
            AppliedAt = utcNow
        };

        try
        {
            using var transaction = CreateSerializableScope();

            var hasOverlap = await _leaveRequestRepository.HasOverlappingLeaveAsync(
                employee.Id,
                startDate,
                endDate,
                excludeLeaveRequestId: null,
                cancellationToken);

            if (hasOverlap)
            {
                throw new ConflictException(
                    "You already have a pending or approved leave request that overlaps these dates.");
            }

            var created = await _leaveRequestRepository.CreateAsync(leaveRequest, cancellationToken);
            transaction.Complete();

            return MapToResponseDto(created);
        }
        catch (Exception ex) when (IsSqlDeadlock(ex))
        {
            throw new ConflictException(
                "A concurrent leave request was submitted for overlapping dates. Please review your leave requests and try again.");
        }
    }

    public async Task<PagedResult<LeaveRequestResponseDto>> GetMyLeavesAsync(
        int userId,
        LeaveQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = NormalizeQueryParameters(queryParameters);
        var user = await GetActiveUserWithRolesAsync(userId, cancellationToken);

        if (user.EmployeeId <= 0)
        {
            throw new BadRequestException("Your user account is not linked to an employee record.");
        }

        var pagedLeaves = await _leaveRequestRepository.GetPagedByEmployeeIdAsync(
            user.EmployeeId,
            normalizedQuery,
            cancellationToken);

        return MapToPagedResponseDto(pagedLeaves);
    }

    public async Task<PagedResult<LeaveRequestResponseDto>> GetTeamLeavesAsync(
        int userId,
        LeaveQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = NormalizeQueryParameters(queryParameters);
        var user = await GetActiveUserWithRolesAsync(userId, cancellationToken);

        if (user.EmployeeId <= 0)
        {
            throw new BadRequestException("Your user account is not linked to an employee record.");
        }

        var pagedLeaves = await _leaveRequestRepository.GetPagedByManagerIdAsync(
            user.EmployeeId,
            normalizedQuery,
            cancellationToken);

        return MapToPagedResponseDto(pagedLeaves);
    }

    public async Task<PagedResult<LeaveRequestResponseDto>> GetCompanyLeavesAsync(
        LeaveQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = NormalizeQueryParameters(queryParameters);
        var pagedLeaves = await _leaveRequestRepository.GetPagedCompanyWideAsync(
            normalizedQuery,
            cancellationToken);

        return MapToPagedResponseDto(pagedLeaves);
    }

    public async Task<LeaveRequestResponseDto> GetLeaveByIdAsync(
        int userId,
        int leaveId,
        CancellationToken cancellationToken = default)
    {
        if (leaveId <= 0)
        {
            throw new NotFoundException($"Leave request with ID {leaveId} was not found.");
        }

        var user = await GetActiveUserWithRolesAsync(userId, cancellationToken);
        var hasCompanyWideAccess = HasRole(user, "Admin") || HasRole(user, "HR");
        var isManager = HasRole(user, "Manager");

        var leave = await _leaveRequestRepository.GetByIdWithDetailsAsync(
            leaveId,
            includeDeletedEmployees: hasCompanyWideAccess,
            cancellationToken);

        if (leave is null)
        {
            throw new NotFoundException($"Leave request with ID {leaveId} was not found.");
        }

        if (hasCompanyWideAccess)
        {
            return MapToResponseDto(leave);
        }

        if (user.EmployeeId <= 0 || leave.Employee is null || leave.Employee.IsDeleted)
        {
            throw new NotFoundException($"Leave request with ID {leaveId} was not found.");
        }

        var isOwner = leave.EmployeeId == user.EmployeeId;
        var isDirectManager = isManager && leave.Employee.ManagerId == user.EmployeeId;

        if (!isOwner && !isDirectManager)
        {
            throw new NotFoundException($"Leave request with ID {leaveId} was not found.");
        }

        return MapToResponseDto(leave);
    }

    public Task<LeaveRequestResponseDto> ApproveLeaveAsync(
        int userId,
        int leaveId,
        ReviewLeaveRequestDto? reviewDto = null,
        CancellationToken cancellationToken = default)
    {
        return ReviewLeaveCoreAsync(
            userId,
            leaveId,
            LeaveStatus.Approved,
            reviewDto,
            cancellationToken);
    }

    public Task<LeaveRequestResponseDto> RejectLeaveAsync(
        int userId,
        int leaveId,
        ReviewLeaveRequestDto reviewDto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reviewDto);

        return ReviewLeaveCoreAsync(
            userId,
            leaveId,
            LeaveStatus.Rejected,
            reviewDto,
            cancellationToken);
    }

    public async Task<LeaveRequestResponseDto> CancelLeaveAsync(
        int userId,
        int leaveId,
        CancellationToken cancellationToken = default)
    {
        if (leaveId <= 0)
        {
            throw new NotFoundException($"Leave request with ID {leaveId} was not found.");
        }

        var user = await GetActiveUserWithRolesAsync(userId, cancellationToken);
        if (user.EmployeeId <= 0)
        {
            throw new BadRequestException("Your user account is not linked to an employee record.");
        }

        var leave = await _leaveRequestRepository.GetByIdForUpdateAsync(leaveId, cancellationToken);
        if (leave is null ||
            leave.Employee is null ||
            leave.Employee.IsDeleted ||
            leave.EmployeeId != user.EmployeeId)
        {
            throw new NotFoundException($"Leave request with ID {leaveId} was not found.");
        }

        if (leave.Status != LeaveStatus.Pending)
        {
            throw new ConflictException(
                $"Only pending leave requests can be cancelled. Current status: {leave.Status}.");
        }

        var todayUtc = DateTime.UtcNow.Date;
        if (leave.StartDate.Date <= todayUtc)
        {
            throw new BadRequestException("Leave requests can only be cancelled before the leave start date.");
        }

        leave.Status = LeaveStatus.Cancelled;

        await SaveWithConcurrencyHandlingAsync(leave, cancellationToken);

        var updated = await _leaveRequestRepository.GetByIdWithDetailsAsync(
            leave.Id,
            includeDeletedEmployees: true,
            cancellationToken) ?? leave;

        return MapToResponseDto(updated);
    }

    public Task<LeaveSummaryDto> GetCompanySummaryAsync(CancellationToken cancellationToken = default)
    {
        return _leaveRequestRepository.GetCompanySummaryAsync(DateTime.UtcNow.Date, cancellationToken);
    }

    private async Task<LeaveRequestResponseDto> ReviewLeaveCoreAsync(
        int userId,
        int leaveId,
        LeaveStatus targetStatus,
        ReviewLeaveRequestDto? reviewDto,
        CancellationToken cancellationToken)
    {
        if (leaveId <= 0)
        {
            throw new NotFoundException($"Leave request with ID {leaveId} was not found.");
        }

        var trimmedComments = string.IsNullOrWhiteSpace(reviewDto?.ReviewerComments)
            ? null
            : reviewDto!.ReviewerComments!.Trim();

        if (trimmedComments is not null && trimmedComments.Length > MaxReviewerCommentsLength)
        {
            throw new BadRequestException(
                $"Reviewer comments cannot exceed {MaxReviewerCommentsLength} characters.");
        }

        if (targetStatus == LeaveStatus.Rejected && string.IsNullOrWhiteSpace(trimmedComments))
        {
            throw new BadRequestException("Reviewer comments are required when rejecting a leave request.");
        }

        var reviewerUser = await GetActiveUserWithRolesAsync(userId, cancellationToken);
        var isAdmin = HasRole(reviewerUser, "Admin");
        var isManager = HasRole(reviewerUser, "Manager");

        if (!isAdmin && !isManager)
        {
            throw new ForbiddenException("Only Admin and Manager users can review leave requests.");
        }

        var leave = await _leaveRequestRepository.GetByIdForUpdateAsync(leaveId, cancellationToken);
        if (leave is null)
        {
            throw new NotFoundException($"Leave request with ID {leaveId} was not found.");
        }

        if (reviewerUser.EmployeeId > 0 && leave.EmployeeId == reviewerUser.EmployeeId)
        {
            throw new ForbiddenException("You cannot approve or reject your own leave request.");
        }

        if (!isAdmin)
        {
            // Managers can review only direct reports assigned to them in the current database state.
            if (reviewerUser.EmployeeId <= 0 ||
                leave.Employee is null ||
                leave.Employee.IsDeleted ||
                leave.Employee.ManagerId != reviewerUser.EmployeeId)
            {
                throw new NotFoundException($"Leave request with ID {leaveId} was not found.");
            }
        }

        if (targetStatus == LeaveStatus.Approved &&
            (leave.Employee is null ||
             leave.Employee.IsDeleted ||
             leave.Employee.Status == EmployeeStatus.Inactive ||
             leave.Employee.Status == EmployeeStatus.Terminated))
        {
            throw new ConflictException(
                "Cannot approve a leave request for an inactive, terminated, or deleted employee.");
        }

        if (leave.Status != LeaveStatus.Pending)
        {
            var actionLabel = targetStatus == LeaveStatus.Approved ? "approved" : "rejected";
            throw new ConflictException(
                $"Only pending leave requests can be {actionLabel}. Current status: {leave.Status}.");
        }

        leave.Status = targetStatus;
        leave.ReviewedBy = reviewerUser.Id;
        leave.ReviewedAt = DateTime.UtcNow;
        leave.ReviewerComments = trimmedComments;

        if (targetStatus == LeaveStatus.Approved)
        {
            try
            {
                using var transaction = CreateSerializableScope();

                var hasApprovedOverlap = await _leaveRequestRepository.HasOverlappingApprovedLeaveAsync(
                    leave.EmployeeId,
                    leave.StartDate,
                    leave.EndDate,
                    excludeLeaveRequestId: leave.Id,
                    cancellationToken);

                if (hasApprovedOverlap)
                {
                    throw new ConflictException(
                        "Cannot approve this request because it overlaps another approved leave request.");
                }

                await SaveWithConcurrencyHandlingAsync(leave, cancellationToken);
                transaction.Complete();
            }
            catch (Exception ex) when (IsSqlDeadlock(ex))
            {
                throw new ConflictException(
                    "This leave request could not be approved due to a concurrent leave update. Please refresh and try again.");
            }
        }
        else
        {
            await SaveWithConcurrencyHandlingAsync(leave, cancellationToken);
        }

        var updated = await _leaveRequestRepository.GetByIdWithDetailsAsync(
            leave.Id,
            includeDeletedEmployees: true,
            cancellationToken) ?? leave;

        return MapToResponseDto(updated);
    }

    private async Task SaveWithConcurrencyHandlingAsync(
        LeaveRequest leave,
        CancellationToken cancellationToken)
    {
        try
        {
            await _leaveRequestRepository.UpdateAndSaveAsync(leave, cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "This leave request was already modified by another user. Please refresh and try again.");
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

    private static bool HasRole(User user, string roleName)
    {
        return (user.UserRoles ?? Enumerable.Empty<UserRole>())
            .Any(ur =>
                ur?.Role is not null &&
                string.Equals(ur.Role.Name?.Trim(), roleName, StringComparison.OrdinalIgnoreCase));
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

    private static LeaveQueryParametersDto NormalizeQueryParameters(LeaveQueryParametersDto? queryParameters)
    {
        queryParameters ??= new LeaveQueryParametersDto();

        if (queryParameters.PageNumber < 1)
        {
            throw new BadRequestException("PageNumber must be greater than or equal to 1.");
        }

        if (queryParameters.PageSize < 1 || queryParameters.PageSize > MaxPageSize)
        {
            throw new BadRequestException($"PageSize must be between 1 and {MaxPageSize}.");
        }

        if (queryParameters.DepartmentId.HasValue && queryParameters.DepartmentId.Value < 1)
        {
            throw new BadRequestException("DepartmentId must be a valid positive ID.");
        }

        if (queryParameters.Status.HasValue && !Enum.IsDefined(typeof(LeaveStatus), queryParameters.Status.Value))
        {
            throw new BadRequestException("Invalid leave status value.");
        }

        if (queryParameters.LeaveType.HasValue && !Enum.IsDefined(typeof(LeaveType), queryParameters.LeaveType.Value))
        {
            throw new BadRequestException("Invalid leave type value.");
        }

        if (queryParameters.FromDate.HasValue &&
            queryParameters.ToDate.HasValue &&
            queryParameters.ToDate.Value.Date < queryParameters.FromDate.Value.Date)
        {
            throw new BadRequestException("ToDate cannot be earlier than FromDate.");
        }

        if (!LeaveQueryParametersDto.IsValidSortBy(queryParameters.SortBy))
        {
            throw new BadRequestException(
                $"SortBy must be one of the following values: {string.Join(", ", LeaveQueryParametersDto.AllowedSortFields)}.");
        }

        if (!LeaveQueryParametersDto.IsValidSortOrder(queryParameters.SortOrder))
        {
            throw new BadRequestException(
                $"SortOrder must be one of the following values: {string.Join(", ", LeaveQueryParametersDto.AllowedSortOrders)}.");
        }

        return new LeaveQueryParametersDto
        {
            PageNumber = queryParameters.PageNumber,
            PageSize = queryParameters.PageSize,
            Status = queryParameters.Status,
            LeaveType = queryParameters.LeaveType,
            DepartmentId = queryParameters.DepartmentId,
            Search = string.IsNullOrWhiteSpace(queryParameters.Search)
                ? null
                : queryParameters.Search.Trim(),
            FromDate = queryParameters.FromDate?.Date,
            ToDate = queryParameters.ToDate?.Date,
            SortBy = string.IsNullOrWhiteSpace(queryParameters.SortBy)
                ? LeaveQueryParametersDto.DefaultSortBy
                : queryParameters.SortBy.Trim(),
            SortOrder = string.IsNullOrWhiteSpace(queryParameters.SortOrder)
                ? LeaveQueryParametersDto.DefaultSortOrder
                : queryParameters.SortOrder.Trim().ToLowerInvariant()
        };
    }

    private static PagedResult<LeaveRequestResponseDto> MapToPagedResponseDto(PagedResult<LeaveRequest> pagedLeaves)
    {
        return new PagedResult<LeaveRequestResponseDto>
        {
            Items = pagedLeaves.Items.Select(MapToResponseDto).ToList(),
            PageNumber = pagedLeaves.PageNumber,
            PageSize = pagedLeaves.PageSize,
            TotalCount = pagedLeaves.TotalCount
        };
    }

    private static LeaveRequestResponseDto MapToResponseDto(LeaveRequest leave)
    {
        var employee = leave.Employee;

        return new LeaveRequestResponseDto
        {
            Id = leave.Id,
            EmployeeId = leave.EmployeeId,
            EmployeeCode = employee?.EmployeeCode ?? string.Empty,
            EmployeeName = employee is null ? string.Empty : $"{employee.FirstName} {employee.LastName}".Trim(),
            DepartmentName = employee?.Department?.Name ?? string.Empty,
            DesignationTitle = employee?.Designation?.Title ?? string.Empty,
            LeaveType = leave.LeaveType,
            StartDate = leave.StartDate,
            EndDate = leave.EndDate,
            TotalDays = leave.TotalDays,
            Reason = leave.Reason,
            Status = leave.Status,
            AppliedAt = leave.AppliedAt,
            ReviewedBy = leave.ReviewedBy,
            ReviewerName = leave.Reviewer?.Username,
            ReviewedAt = leave.ReviewedAt,
            ReviewerComments = leave.ReviewerComments
        };
    }
}
