using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Repositories.Contracts;

public interface IRefreshTokenRepository : IGenericRepository<RefreshToken>
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task<RefreshToken?> GetByTokenHashWithUserAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RefreshToken>> GetActiveTokensByUserIdAsync(
        int userId,
        DateTime utcNow,
        CancellationToken cancellationToken = default);

    Task<bool> TryRevokeTokenAsync(
        int refreshTokenId,
        DateTime utcNow,
        CancellationToken cancellationToken = default);

    Task<int> RevokeAllActiveTokensForUserAsync(
        int userId,
        DateTime utcNow,
        CancellationToken cancellationToken = default);

    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default);
}
