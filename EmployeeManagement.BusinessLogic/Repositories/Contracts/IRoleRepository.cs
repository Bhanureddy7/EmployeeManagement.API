using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Repositories.Contracts;

public interface IRoleRepository : IGenericRepository<Role>
{
    Task<IReadOnlyList<Role>> GetAllOrderedAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Role>> GetByIdsAsync(
        IReadOnlyCollection<int> roleIds,
        CancellationToken cancellationToken = default);
}
