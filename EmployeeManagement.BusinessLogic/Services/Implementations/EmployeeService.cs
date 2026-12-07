using EmployeeManagement.BusinessLogic.Exceptions;
using EmployeeManagement.BusinessLogic.Helpers;
using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Employees;
using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.BusinessLogic.Services.Implementations;

public class EmployeeService : IEmployeeService
{
    public const int DefaultPageNumber = 1;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    private readonly IEmployeeRepository _employeeRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDesignationRepository _designationRepository;
    private readonly IUserRepository _userRepository;

    public EmployeeService(
        IEmployeeRepository employeeRepository,
        IDepartmentRepository departmentRepository,
        IDesignationRepository designationRepository,
        IUserRepository userRepository)
    {
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _designationRepository = designationRepository;
        _userRepository = userRepository;
    }

    public async Task<IReadOnlyList<Employee>> GetAllEmployeesAsync(CancellationToken cancellationToken = default)
    {
        return await _employeeRepository.GetAllWithDetailsAsync(cancellationToken);
    }

    public async Task<PagedResult<Employee>> GetPagedEmployeesAsync(
        EmployeeQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = NormalizeQueryParameters(queryParameters);
        return await _employeeRepository.GetPagedWithDetailsAsync(normalizedQuery, scopedManagerId: null, cancellationToken);
    }

    public async Task<PagedResult<Employee>> GetPagedEmployeesAsync(
        EmployeeQueryParametersDto? queryParameters,
        int userId,
        bool hasCompanyWideAccess,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = NormalizeQueryParameters(queryParameters);

        int? scopedManagerId = null;
        if (!hasCompanyWideAccess)
        {
            scopedManagerId = await ResolveScopedManagerEmployeeIdAsync(userId, cancellationToken);
            if (!scopedManagerId.HasValue)
            {
                return new PagedResult<Employee>
                {
                    Items = Array.Empty<Employee>(),
                    PageNumber = normalizedQuery.PageNumber,
                    PageSize = normalizedQuery.PageSize,
                    TotalCount = 0
                };
            }
        }

        return await _employeeRepository.GetPagedWithDetailsAsync(normalizedQuery, scopedManagerId, cancellationToken);
    }

    public async Task<Employee> GetEmployeeByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        if (employee is null)
        {
            throw new NotFoundException($"Employee with ID {id} was not found.");
        }

        return employee;
    }

    public async Task<Employee> GetEmployeeByIdAsync(
        int id,
        int userId,
        bool hasCompanyWideAccess,
        bool includeDirectReports = true,
        CancellationToken cancellationToken = default)
    {
        if (hasCompanyWideAccess)
        {
            return await GetEmployeeByIdAsync(id, cancellationToken);
        }

        var linkedEmployeeId = await ResolveScopedManagerEmployeeIdAsync(userId, cancellationToken);

        // Return 404 when out of scope so Managers and Employees cannot probe employee IDs.
        if (!linkedEmployeeId.HasValue || (!includeDirectReports && id != linkedEmployeeId.Value))
        {
            throw new NotFoundException($"Employee with ID {id} was not found.");
        }

        var employee = await _employeeRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        if (employee is null)
        {
            throw new NotFoundException($"Employee with ID {id} was not found.");
        }

        var isSelf = employee.Id == linkedEmployeeId.Value;
        var isDirectReport = includeDirectReports && employee.ManagerId == linkedEmployeeId.Value;

        if (!isSelf && !isDirectReport)
        {
            throw new NotFoundException($"Employee with ID {id} was not found.");
        }

        return employee;
    }

    public async Task<Employee> CreateEmployeeAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(employee);

        var normalized = NormalizeEmployeeFields(employee);
        await ValidateEmployeeAsync(normalized, excludeEmployeeId: null, cancellationToken);

        var newEmployee = new Employee
        {
            EmployeeCode = normalized.EmployeeCode,
            FirstName = normalized.FirstName,
            LastName = normalized.LastName,
            WorkEmail = normalized.WorkEmail,
            PhoneNumber = normalized.PhoneNumber,
            DateOfBirth = normalized.DateOfBirth,
            DateOfJoining = normalized.DateOfJoining,
            Status = normalized.Status,
            DepartmentId = normalized.DepartmentId,
            DesignationId = normalized.DesignationId,
            ManagerId = normalized.ManagerId,
            IsDeleted = false,
            DeletedAt = null
        };

        await _employeeRepository.AddAsync(newEmployee, cancellationToken);
        await SaveEmployeeChangesAsync(cancellationToken);

        return await _employeeRepository.GetByIdWithDetailsAsync(newEmployee.Id, cancellationToken) ?? newEmployee;
    }

    public async Task<Employee> UpdateEmployeeAsync(int id, Employee employee, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(employee);

        var existingEmployee = await _employeeRepository.GetByIdAsync(id, cancellationToken);
        if (existingEmployee is null)
        {
            throw new NotFoundException($"Employee with ID {id} was not found.");
        }

        if (existingEmployee.IsDeleted)
        {
            throw new BadRequestException("Soft-deleted employees cannot be modified.");
        }

        var normalized = NormalizeEmployeeFields(employee);
        await ValidateEmployeeAsync(normalized, excludeEmployeeId: id, cancellationToken);

        existingEmployee.EmployeeCode = normalized.EmployeeCode;
        existingEmployee.FirstName = normalized.FirstName;
        existingEmployee.LastName = normalized.LastName;
        existingEmployee.WorkEmail = normalized.WorkEmail;
        existingEmployee.PhoneNumber = normalized.PhoneNumber;
        existingEmployee.DateOfBirth = normalized.DateOfBirth;
        existingEmployee.DateOfJoining = normalized.DateOfJoining;
        existingEmployee.Status = normalized.Status;
        existingEmployee.DepartmentId = normalized.DepartmentId;
        existingEmployee.DesignationId = normalized.DesignationId;
        existingEmployee.ManagerId = normalized.ManagerId;

        _employeeRepository.Update(existingEmployee);
        await SaveEmployeeChangesAsync(cancellationToken);

        return await _employeeRepository.GetByIdWithDetailsAsync(existingEmployee.Id, cancellationToken) ?? existingEmployee;
    }

    public async Task SoftDeleteEmployeeAsync(int id, CancellationToken cancellationToken = default)
    {
        var existingEmployee = await _employeeRepository.GetByIdAsync(id, cancellationToken);
        if (existingEmployee is null)
        {
            throw new NotFoundException($"Employee with ID {id} was not found.");
        }

        if (existingEmployee.IsDeleted)
        {
            throw new BadRequestException("Employee is already deleted.");
        }

        var directReports = await _employeeRepository.GetDirectReportsAsync(id, cancellationToken);
        if (directReports.Count > 0)
        {
            throw new ConflictException(
                $"Cannot delete employee with ID {id} because {directReports.Count} active employee(s) report to them. Reassign direct reports first.");
        }

        _employeeRepository.Delete(existingEmployee);
        await _employeeRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Employee>> GetEmployeesByDepartmentAsync(
        int departmentId,
        CancellationToken cancellationToken = default)
    {
        await EnsureDepartmentExistsAsync(departmentId, cancellationToken);
        return await _employeeRepository.GetByDepartmentIdAsync(departmentId, scopedManagerId: null, cancellationToken);
    }

    public async Task<IReadOnlyList<Employee>> GetEmployeesByDepartmentAsync(
        int departmentId,
        int userId,
        bool hasCompanyWideAccess,
        CancellationToken cancellationToken = default)
    {
        int? scopedManagerId = null;
        if (!hasCompanyWideAccess)
        {
            scopedManagerId = await ResolveScopedManagerEmployeeIdAsync(userId, cancellationToken);
            if (!scopedManagerId.HasValue)
            {
                await EnsureDepartmentExistsAsync(departmentId, cancellationToken);
                return Array.Empty<Employee>();
            }
        }

        await EnsureDepartmentExistsAsync(departmentId, cancellationToken);
        return await _employeeRepository.GetByDepartmentIdAsync(departmentId, scopedManagerId, cancellationToken);
    }

    public async Task<IReadOnlyList<Employee>> GetDirectReportsAsync(
        int managerId,
        CancellationToken cancellationToken = default)
    {
        var manager = await _employeeRepository.GetByIdWithDetailsAsync(managerId, cancellationToken);
        if (manager is null)
        {
            throw new NotFoundException($"Manager with ID {managerId} was not found.");
        }

        return await _employeeRepository.GetDirectReportsAsync(managerId, cancellationToken);
    }

    public async Task<IReadOnlyList<Employee>> GetDirectReportsAsync(
        int managerId,
        int userId,
        bool hasCompanyWideAccess,
        CancellationToken cancellationToken = default)
    {
        if (!hasCompanyWideAccess)
        {
            var managerEmployeeId = await ResolveScopedManagerEmployeeIdAsync(userId, cancellationToken);

            // Return 404 when requesting another manager's direct reports to avoid exposing manager IDs.
            if (!managerEmployeeId.HasValue || managerId != managerEmployeeId.Value)
            {
                throw new NotFoundException($"Manager with ID {managerId} was not found.");
            }
        }

        return await GetDirectReportsAsync(managerId, cancellationToken);
    }

    private static EmployeeQueryParametersDto NormalizeQueryParameters(EmployeeQueryParametersDto? queryParameters)
    {
        queryParameters ??= new EmployeeQueryParametersDto();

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

        if (queryParameters.DesignationId.HasValue && queryParameters.DesignationId.Value < 1)
        {
            throw new BadRequestException("DesignationId must be a valid positive ID.");
        }

        if (queryParameters.Status.HasValue && !Enum.IsDefined(typeof(EmployeeStatus), queryParameters.Status.Value))
        {
            throw new BadRequestException("Invalid employee status value.");
        }

        if (!EmployeeQueryParametersDto.IsValidSortBy(queryParameters.SortBy))
        {
            throw new BadRequestException(
                $"SortBy must be one of the following values: {string.Join(", ", EmployeeQueryParametersDto.AllowedSortFields)}.");
        }

        if (!EmployeeQueryParametersDto.IsValidSortOrder(queryParameters.SortOrder))
        {
            throw new BadRequestException(
                $"SortOrder must be one of the following values: {string.Join(", ", EmployeeQueryParametersDto.AllowedSortOrders)}.");
        }

        return new EmployeeQueryParametersDto
        {
            Search = string.IsNullOrWhiteSpace(queryParameters.Search)
                ? null
                : queryParameters.Search.Trim(),
            DepartmentId = queryParameters.DepartmentId,
            DesignationId = queryParameters.DesignationId,
            Status = queryParameters.Status,
            SortBy = string.IsNullOrWhiteSpace(queryParameters.SortBy)
                ? EmployeeQueryParametersDto.DefaultSortBy
                : queryParameters.SortBy.Trim(),
            SortOrder = string.IsNullOrWhiteSpace(queryParameters.SortOrder)
                ? EmployeeQueryParametersDto.DefaultSortOrder
                : queryParameters.SortOrder.Trim().ToLowerInvariant(),
            PageNumber = queryParameters.PageNumber,
            PageSize = queryParameters.PageSize
        };
    }

    private async Task EnsureDepartmentExistsAsync(int departmentId, CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetByIdAsync(departmentId, cancellationToken);
        if (department is null)
        {
            throw new NotFoundException($"Department with ID {departmentId} was not found.");
        }
    }

    private async Task<int?> ResolveScopedManagerEmployeeIdAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetActiveByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new UnauthorizedException("User account is inactive or no longer exists.");
        }

        return user.EmployeeId;
    }

    private async Task SaveEmployeeChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _employeeRepository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (SqlExceptionHelper.TryGetSqlUniqueViolation(ex, out var sqlException))
        {
            throw CreateEmployeeConflictException(sqlException!);
        }
    }

    private static ConflictException CreateEmployeeConflictException(SqlException sqlException)
    {
        if (sqlException.Message.Contains("UX_Employees_EmployeeCode", StringComparison.OrdinalIgnoreCase))
        {
            return new ConflictException("An employee with this employee code already exists.");
        }

        if (sqlException.Message.Contains("UX_Employees_WorkEmail", StringComparison.OrdinalIgnoreCase))
        {
            return new ConflictException("An employee with this work email already exists.");
        }

        return new ConflictException("An employee with the same employee code or work email already exists.");
    }

    private static NormalizedEmployeeData NormalizeEmployeeFields(Employee employee)
    {
        var employeeCode = (employee.EmployeeCode ?? string.Empty).Trim().ToUpperInvariant();
        var firstName = (employee.FirstName ?? string.Empty).Trim();
        var lastName = (employee.LastName ?? string.Empty).Trim();
        var workEmail = (employee.WorkEmail ?? string.Empty).Trim().ToLowerInvariant();
        var phoneNumber = string.IsNullOrWhiteSpace(employee.PhoneNumber)
            ? null
            : employee.PhoneNumber.Trim();
        var dateOfBirth = employee.DateOfBirth?.Date;
        var dateOfJoining = employee.DateOfJoining == default ? default : employee.DateOfJoining.Date;

        return new NormalizedEmployeeData(
            employeeCode,
            firstName,
            lastName,
            workEmail,
            phoneNumber,
            dateOfBirth,
            dateOfJoining,
            employee.Status,
            employee.DepartmentId,
            employee.DesignationId,
            employee.ManagerId);
    }

    private async Task ValidateEmployeeAsync(
        NormalizedEmployeeData employee,
        int? excludeEmployeeId,
        CancellationToken cancellationToken)
    {
        ValidateRequiredFieldsAndDates(employee);

        if (await _employeeRepository.ExistsByEmployeeCodeIncludingDeletedAsync(
                employee.EmployeeCode, excludeEmployeeId, cancellationToken))
        {
            throw new ConflictException($"An employee with code '{employee.EmployeeCode}' already exists.");
        }

        if (await _employeeRepository.ExistsByWorkEmailIncludingDeletedAsync(
                employee.WorkEmail, excludeEmployeeId, cancellationToken))
        {
            throw new ConflictException($"An employee with work email '{employee.WorkEmail}' already exists.");
        }

        var department = await _departmentRepository.GetByIdAsync(employee.DepartmentId, cancellationToken);
        if (department is null)
        {
            throw new NotFoundException($"Department with ID {employee.DepartmentId} was not found.");
        }

        if (!department.IsActive)
        {
            throw new BadRequestException($"Department '{department.Name}' is inactive and cannot be assigned.");
        }

        var designation = await _designationRepository.GetByIdAsync(employee.DesignationId, cancellationToken);
        if (designation is null)
        {
            throw new NotFoundException($"Designation with ID {employee.DesignationId} was not found.");
        }

        if (!designation.IsActive)
        {
            throw new BadRequestException($"Designation '{designation.Title}' is inactive and cannot be assigned.");
        }

        await ValidateManagerHierarchyAsync(excludeEmployeeId, employee.ManagerId, cancellationToken);
    }

    private static void ValidateRequiredFieldsAndDates(NormalizedEmployeeData employee)
    {
        if (string.IsNullOrWhiteSpace(employee.EmployeeCode))
        {
            throw new BadRequestException("Employee code is required.");
        }

        if (string.IsNullOrWhiteSpace(employee.FirstName))
        {
            throw new BadRequestException("First name is required.");
        }

        if (string.IsNullOrWhiteSpace(employee.LastName))
        {
            throw new BadRequestException("Last name is required.");
        }

        if (string.IsNullOrWhiteSpace(employee.WorkEmail))
        {
            throw new BadRequestException("Work email is required.");
        }

        if (employee.DateOfJoining == default)
        {
            throw new BadRequestException("Date of joining is required.");
        }

        if (employee.DateOfBirth.HasValue)
        {
            if (employee.DateOfBirth.Value >= DateTime.UtcNow.Date)
            {
                throw new BadRequestException("Date of birth must be in the past.");
            }

            if (employee.DateOfBirth.Value >= employee.DateOfJoining)
            {
                throw new BadRequestException("Date of birth must be earlier than date of joining.");
            }
        }

        if (!Enum.IsDefined(typeof(EmployeeStatus), employee.Status))
        {
            throw new BadRequestException("Invalid employee status value.");
        }
    }

    private async Task ValidateManagerHierarchyAsync(
        int? employeeId,
        int? managerId,
        CancellationToken cancellationToken)
    {
        if (!managerId.HasValue)
        {
            return;
        }

        if (employeeId.HasValue && managerId.Value == employeeId.Value)
        {
            throw new BadRequestException("An employee cannot be assigned as their own manager.");
        }

        var visitedEmployeeIds = new HashSet<int>();
        if (employeeId.HasValue)
        {
            visitedEmployeeIds.Add(employeeId.Value);
        }

        var currentManagerId = managerId;
        var isFirstHop = true;

        while (currentManagerId.HasValue)
        {
            if (!visitedEmployeeIds.Add(currentManagerId.Value))
            {
                throw new BadRequestException("Circular manager hierarchy is not allowed.");
            }

            var manager = await _employeeRepository.GetByIdWithDetailsAsync(currentManagerId.Value, cancellationToken);
            if (manager is null)
            {
                if (isFirstHop)
                {
                    throw new NotFoundException($"Manager with ID {managerId.Value} was not found or has been deleted.");
                }

                break;
            }

            if (isFirstHop && manager.Status is EmployeeStatus.Inactive or EmployeeStatus.Terminated)
            {
                throw new BadRequestException(
                    $"Employee '{manager.FirstName} {manager.LastName}' has status '{manager.Status}' and cannot be assigned as a manager.");
            }

            isFirstHop = false;
            currentManagerId = manager.ManagerId;
        }
    }

    private sealed record NormalizedEmployeeData(
        string EmployeeCode,
        string FirstName,
        string LastName,
        string WorkEmail,
        string? PhoneNumber,
        DateTime? DateOfBirth,
        DateTime DateOfJoining,
        EmployeeStatus Status,
        int DepartmentId,
        int DesignationId,
        int? ManagerId);
}
