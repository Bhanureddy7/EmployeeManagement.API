using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Employees;
using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Services.Contracts;

public interface IEmployeeService
{
    Task<IReadOnlyList<Employee>> GetAllEmployeesAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<Employee>> GetPagedEmployeesAsync(
        EmployeeQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<Employee>> GetPagedEmployeesAsync(
        EmployeeQueryParametersDto? queryParameters,
        int userId,
        bool hasCompanyWideAccess,
        CancellationToken cancellationToken = default);

    Task<Employee> GetEmployeeByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Employee> GetEmployeeByIdAsync(
        int id,
        int userId,
        bool hasCompanyWideAccess,
        bool includeDirectReports = true,
        CancellationToken cancellationToken = default);

    Task<Employee> CreateEmployeeAsync(Employee employee, CancellationToken cancellationToken = default);

    Task<Employee> UpdateEmployeeAsync(int id, Employee employee, CancellationToken cancellationToken = default);

    Task SoftDeleteEmployeeAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Employee>> GetEmployeesByDepartmentAsync(int departmentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Employee>> GetEmployeesByDepartmentAsync(
        int departmentId,
        int userId,
        bool hasCompanyWideAccess,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Employee>> GetDirectReportsAsync(int managerId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Employee>> GetDirectReportsAsync(
        int managerId,
        int userId,
        bool hasCompanyWideAccess,
        CancellationToken cancellationToken = default);
}
