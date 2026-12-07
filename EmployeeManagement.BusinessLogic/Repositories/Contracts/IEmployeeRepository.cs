using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Employees;
using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Repositories.Contracts;

public interface IEmployeeRepository : IGenericRepository<Employee>
{
    Task<IReadOnlyList<Employee>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<Employee>> GetPagedWithDetailsAsync(
        EmployeeQueryParametersDto queryParameters,
        int? scopedManagerId = null,
        CancellationToken cancellationToken = default);

    Task<Employee?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Employee>> GetByDepartmentIdAsync(
        int departmentId,
        int? scopedManagerId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Employee>> GetDirectReportsAsync(int managerId, CancellationToken cancellationToken = default);

    Task<bool> ExistsByWorkEmailAsync(string workEmail, int? excludeEmployeeId = null, CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmployeeCodeAsync(string employeeCode, int? excludeEmployeeId = null, CancellationToken cancellationToken = default);

    Task<bool> ExistsByWorkEmailIncludingDeletedAsync(string workEmail, int? excludeEmployeeId = null, CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmployeeCodeIncludingDeletedAsync(string employeeCode, int? excludeEmployeeId = null, CancellationToken cancellationToken = default);
}
