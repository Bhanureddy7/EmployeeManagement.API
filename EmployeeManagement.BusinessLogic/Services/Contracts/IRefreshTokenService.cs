namespace EmployeeManagement.BusinessLogic.Services.Contracts;

public interface IRefreshTokenService
{
    string GenerateRefreshToken();

    string HashRefreshToken(string rawRefreshToken);

    DateTime CalculateExpirationUtc(DateTime utcNow);
}
