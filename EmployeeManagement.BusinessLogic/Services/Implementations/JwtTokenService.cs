using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EmployeeManagement.BusinessLogic.Options;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EmployeeManagement.BusinessLogic.Services.Implementations;

public class JwtTokenService : IJwtTokenService
{
    private const int MinimumSecretKeyBytes = 32;
    private readonly JwtSettings _jwtSettings;

    public JwtTokenService(IOptions<JwtSettings> jwtOptions)
    {
        ArgumentNullException.ThrowIfNull(jwtOptions);
        _jwtSettings = jwtOptions.Value;
    }

    /// <inheritdoc />
    public string GenerateAccessToken(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        ValidateUserClaimsData(user);
        ValidateJwtSettings();

        var utcNow = DateTime.UtcNow;
        var expiresAtUtc = utcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes);

        var claims = BuildClaims(user);
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var signingCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            notBefore: utcNow,
            expires: expiresAtUtc,
            signingCredentials: signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static void ValidateUserClaimsData(User user)
    {
        if (user.Id <= 0)
        {
            throw new ArgumentException("User ID must be a positive integer.", nameof(user));
        }

        if (string.IsNullOrWhiteSpace(user.Username))
        {
            throw new ArgumentException("Username is required to generate a JWT.", nameof(user));
        }

        if (string.IsNullOrWhiteSpace(user.Email))
        {
            throw new ArgumentException("Email is required to generate a JWT.", nameof(user));
        }
    }

    private void ValidateJwtSettings()
    {
        if (string.IsNullOrWhiteSpace(_jwtSettings.SecretKey) ||
            Encoding.UTF8.GetByteCount(_jwtSettings.SecretKey) < MinimumSecretKeyBytes)
        {
            throw new InvalidOperationException(
                "JWT SecretKey is not configured or is shorter than 32 bytes. Configure 'Jwt:SecretKey' using User Secrets or environment variables.");
        }

        if (string.IsNullOrWhiteSpace(_jwtSettings.Issuer))
        {
            throw new InvalidOperationException("JWT Issuer is not configured.");
        }

        if (string.IsNullOrWhiteSpace(_jwtSettings.Audience))
        {
            throw new InvalidOperationException("JWT Audience is not configured.");
        }

        if (_jwtSettings.AccessTokenExpirationMinutes <= 0)
        {
            throw new InvalidOperationException("JWT AccessTokenExpirationMinutes must be greater than zero.");
        }
    }

    private static List<Claim> BuildClaims(User user)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, user.Username),
            new(ClaimTypes.Name, user.Username),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var roleNames = (user.UserRoles ?? Enumerable.Empty<UserRole>())
            .Where(ur => ur is not null && ur.Role is not null && !string.IsNullOrWhiteSpace(ur.Role.Name))
            .Select(ur => ur.Role!.Name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var roleName in roleNames)
        {
            claims.Add(new Claim(ClaimTypes.Role, roleName));
        }

        return claims;
    }
}
