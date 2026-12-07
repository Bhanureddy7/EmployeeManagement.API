using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Designations;
using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Repositories.Contracts;

public interface IDesignationRepository : IGenericRepository<Designation>
{
    Task<PagedResult<Designation>> GetPagedAsync(
        DesignationQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Designation>> GetActiveDesignationsAsync(CancellationToken cancellationToken = default);

    Task<Designation?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    Task<bool> ExistsByTitleAsync(string title, int? excludeDesignationId = null, CancellationToken cancellationToken = default);

    Task<bool> ExistsByCodeAsync(string code, int? excludeDesignationId = null, CancellationToken cancellationToken = default);
}
