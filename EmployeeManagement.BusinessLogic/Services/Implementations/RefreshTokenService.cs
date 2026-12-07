using System.Security.Cryptography;
using System.Text;
using EmployeeManagement.BusinessLogic.Options;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EmployeeManagement.BusinessLogic.Services.Implementations;

public class RefreshTokenService : IRefreshTokenService
{
    private const int TokenSizeBytes = 64;
    private readonly JwtSettings _jwtSettings;

    public RefreshTokenService(IOptions<JwtSettings> jwtOptions)
    {
        ArgumentNullException.ThrowIfNull(jwtOptions);
        _jwtSettings = jwtOptions.Value;
    }

    public string GenerateRefreshToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(TokenSizeBytes);
        return Base64UrlEncoder.Encode(randomBytes);
    }

    public string HashRefreshToken(string rawRefreshToken)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            throw new ArgumentException("Refresh token cannot be empty.", nameof(rawRefreshToken));
        }

        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawRefreshToken));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    public DateTime CalculateExpirationUtc(DateTime utcNow)
    {
        if (_jwtSettings.RefreshTokenExpirationDays <= 0)
        {
            throw new InvalidOperationException("JWT RefreshTokenExpirationDays must be greater than zero.");
        }

        return utcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
    }
}
