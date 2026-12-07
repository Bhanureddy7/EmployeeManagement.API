using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Departments;
using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Repositories.Contracts;

public interface IDepartmentRepository : IGenericRepository<Department>
{
    Task<PagedResult<Department>> GetPagedAsync(
        DepartmentQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Department>> GetActiveDepartmentsAsync(CancellationToken cancellationToken = default);

    Task<Department?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(string name, int? excludeDepartmentId = null, CancellationToken cancellationToken = default);

    Task<bool> ExistsByCodeAsync(string code, int? excludeDepartmentId = null, CancellationToken cancellationToken = default);
}
