using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Designations;
using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Services.Contracts;

public interface IDesignationService
{
    Task<IReadOnlyList<Designation>> GetAllDesignationsAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<Designation>> GetPagedDesignationsAsync(
        DesignationQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default);

    Task<Designation> GetDesignationByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Designation> CreateDesignationAsync(Designation designation, CancellationToken cancellationToken = default);

    Task<Designation> UpdateDesignationAsync(int id, Designation designation, CancellationToken cancellationToken = default);

    Task DeactivateDesignationAsync(int id, CancellationToken cancellationToken = default);
}
