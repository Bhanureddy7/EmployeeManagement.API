using EmployeeManagement.BusinessLogic.Exceptions;
using EmployeeManagement.BusinessLogic.Helpers;
using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Departments;
using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Services.Implementations;

public class DepartmentService : IDepartmentService
{
    private readonly IDepartmentRepository _departmentRepository;

    public DepartmentService(IDepartmentRepository departmentRepository)
    {
        _departmentRepository = departmentRepository;
    }

    public async Task<IReadOnlyList<Department>> GetAllDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        return await _departmentRepository.GetAllAsync(cancellationToken);
    }

    public async Task<PagedResult<Department>> GetPagedDepartmentsAsync(
        DepartmentQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = LookupQueryHelper.ValidateAndNormalize(queryParameters);
        return await _departmentRepository.GetPagedAsync(normalizedQuery, cancellationToken);
    }

    public async Task<Department> GetDepartmentByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var department = await _departmentRepository.GetByIdAsync(id, cancellationToken);
        if (department is null)
        {
            throw new NotFoundException($"Department with ID {id} was not found.");
        }

        return department;
    }

    public async Task<Department> CreateDepartmentAsync(Department department, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(department);

        var normalized = NormalizeDepartmentFields(department);
        await ValidateDepartmentAsync(normalized, excludeDepartmentId: null, cancellationToken);

        var newDepartment = new Department
        {
            Name = normalized.Name,
            Code = normalized.Code,
            Description = normalized.Description,
            IsActive = normalized.IsActive
        };

        await _departmentRepository.AddAsync(newDepartment, cancellationToken);
        await _departmentRepository.SaveChangesAsync(cancellationToken);

        return newDepartment;
    }

    public async Task<Department> UpdateDepartmentAsync(
        int id,
        Department department,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(department);

        var existingDepartment = await _departmentRepository.GetByIdAsync(id, cancellationToken);
        if (existingDepartment is null)
        {
            throw new NotFoundException($"Department with ID {id} was not found.");
        }

        var normalized = NormalizeDepartmentFields(department);
        await ValidateDepartmentAsync(normalized, excludeDepartmentId: id, cancellationToken);

        existingDepartment.Name = normalized.Name;
        existingDepartment.Code = normalized.Code;
        existingDepartment.Description = normalized.Description;
        existingDepartment.IsActive = normalized.IsActive;

        _departmentRepository.Update(existingDepartment);
        await _departmentRepository.SaveChangesAsync(cancellationToken);

        return existingDepartment;
    }

    public async Task DeactivateDepartmentAsync(int id, CancellationToken cancellationToken = default)
    {
        var existingDepartment = await _departmentRepository.GetByIdAsync(id, cancellationToken);
        if (existingDepartment is null)
        {
            throw new NotFoundException($"Department with ID {id} was not found.");
        }

        if (!existingDepartment.IsActive)
        {
            return;
        }

        existingDepartment.IsActive = false;

        _departmentRepository.Update(existingDepartment);
        await _departmentRepository.SaveChangesAsync(cancellationToken);
    }

    private static NormalizedDepartmentData NormalizeDepartmentFields(Department department)
    {
        var name = (department.Name ?? string.Empty).Trim();
        var code = (department.Code ?? string.Empty).Trim().ToUpperInvariant();
        var description = string.IsNullOrWhiteSpace(department.Description)
            ? null
            : department.Description.Trim();

        return new NormalizedDepartmentData(name, code, description, department.IsActive);
    }

    private async Task ValidateDepartmentAsync(
        NormalizedDepartmentData department,
        int? excludeDepartmentId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(department.Name))
        {
            throw new BadRequestException("Department name is required.");
        }

        if (string.IsNullOrWhiteSpace(department.Code))
        {
            throw new BadRequestException("Department code is required.");
        }

        if (await _departmentRepository.ExistsByNameAsync(department.Name, excludeDepartmentId, cancellationToken))
        {
            throw new ConflictException($"A department with name '{department.Name}' already exists.");
        }

        if (await _departmentRepository.ExistsByCodeAsync(department.Code, excludeDepartmentId, cancellationToken))
        {
            throw new ConflictException($"A department with code '{department.Code}' already exists.");
        }
    }

    private sealed record NormalizedDepartmentData(
        string Name,
        string Code,
        string? Description,
        bool IsActive);
}
