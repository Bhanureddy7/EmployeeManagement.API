using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Departments;
using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Services.Contracts;

public interface IDepartmentService
{
    Task<IReadOnlyList<Department>> GetAllDepartmentsAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<Department>> GetPagedDepartmentsAsync(
        DepartmentQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default);

    Task<Department> GetDepartmentByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Department> CreateDepartmentAsync(Department department, CancellationToken cancellationToken = default);

    Task<Department> UpdateDepartmentAsync(int id, Department department, CancellationToken cancellationToken = default);

    Task DeactivateDepartmentAsync(int id, CancellationToken cancellationToken = default);
}
