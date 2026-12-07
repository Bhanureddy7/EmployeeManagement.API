using EmployeeManagement.BusinessLogic.Exceptions;
using EmployeeManagement.BusinessLogic.Options;
using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Auth;
using EmployeeManagement.Models.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EmployeeManagement.BusinessLogic.Services.Implementations;

public class AuthService : IAuthService
{
    private const string InvalidCredentialsMessage = "Invalid username or password.";
    private const string InvalidRefreshTokenMessage = "Invalid or expired refresh token.";

    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordService _passwordService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IPasswordService passwordService,
        IJwtTokenService jwtTokenService,
        IRefreshTokenService refreshTokenService,
        IOptions<JwtSettings> jwtOptions,
        ILogger<AuthService> logger)
    {
        ArgumentNullException.ThrowIfNull(jwtOptions);

        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordService = passwordService;
        _jwtTokenService = jwtTokenService;
        _refreshTokenService = refreshTokenService;
        _jwtSettings = jwtOptions.Value;
        _logger = logger;
    }

    public async Task<LoginResponseDto> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.UsernameOrEmail) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        var user = await _userRepository.GetActiveByUsernameOrEmailWithRolesAsync(
            request.UsernameOrEmail,
            cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        var isPasswordValid = _passwordService.VerifyPassword(user, request.Password, out var needsRehash);
        if (!isPasswordValid)
        {
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        var utcNow = DateTime.UtcNow;
        user.LastLoginAt = utcNow;
        if (needsRehash)
        {
            user.PasswordHash = _passwordService.HashPassword(user, request.Password);
        }

        var rawRefreshToken = _refreshTokenService.GenerateRefreshToken();
        var refreshTokenExpiresAtUtc = _refreshTokenService.CalculateExpirationUtc(utcNow);
        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _refreshTokenService.HashRefreshToken(rawRefreshToken),
            ExpiresAt = refreshTokenExpiresAtUtc,
            IsRevoked = false
        };

        await _refreshTokenRepository.AddAsync(refreshTokenEntity, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return BuildAuthResponse(user, rawRefreshToken, refreshTokenExpiresAtUtc, utcNow);
    }

    public async Task<LoginResponseDto> RefreshTokenAsync(
        RefreshTokenRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new UnauthorizedException(InvalidRefreshTokenMessage);
        }

        var tokenHash = _refreshTokenService.HashRefreshToken(request.RefreshToken.Trim());
        var existingToken = await _refreshTokenRepository.GetByTokenHashWithUserAsync(tokenHash, cancellationToken);
        if (existingToken is null)
        {
            throw new UnauthorizedException(InvalidRefreshTokenMessage);
        }

        var utcNow = DateTime.UtcNow;

        if (existingToken.IsRevoked)
        {
            await HandleRefreshTokenReuseAsync(existingToken.UserId, utcNow, cancellationToken);
            throw new UnauthorizedException(InvalidRefreshTokenMessage);
        }

        if (existingToken.ExpiresAt <= utcNow)
        {
            await _refreshTokenRepository.TryRevokeTokenAsync(existingToken.Id, utcNow, cancellationToken);
            throw new UnauthorizedException(InvalidRefreshTokenMessage);
        }

        if (existingToken.User is null || !existingToken.User.IsActive)
        {
            await _refreshTokenRepository.RevokeAllActiveTokensForUserAsync(existingToken.UserId, utcNow, cancellationToken);
            throw new UnauthorizedException(InvalidRefreshTokenMessage);
        }

        var rotationResult = await _refreshTokenRepository.ExecuteInTransactionAsync(async ct =>
        {
            var revoked = await _refreshTokenRepository.TryRevokeTokenAsync(existingToken.Id, utcNow, ct);
            if (!revoked)
            {
                return (Succeeded: false, RawRefreshToken: string.Empty, ExpiresAtUtc: default(DateTime));
            }

            var newRawRefreshToken = _refreshTokenService.GenerateRefreshToken();
            var newRefreshTokenExpiresAtUtc = _refreshTokenService.CalculateExpirationUtc(utcNow);
            var replacementToken = new RefreshToken
            {
                UserId = existingToken.UserId,
                TokenHash = _refreshTokenService.HashRefreshToken(newRawRefreshToken),
                ExpiresAt = newRefreshTokenExpiresAtUtc,
                IsRevoked = false
            };

            await _refreshTokenRepository.AddAsync(replacementToken, ct);
            await _refreshTokenRepository.SaveChangesAsync(ct);

            return (Succeeded: true, RawRefreshToken: newRawRefreshToken, ExpiresAtUtc: newRefreshTokenExpiresAtUtc);
        }, cancellationToken);

        if (!rotationResult.Succeeded)
        {
            await HandleRefreshTokenReuseAsync(existingToken.UserId, utcNow, cancellationToken);
            throw new UnauthorizedException(InvalidRefreshTokenMessage);
        }

        return BuildAuthResponse(
            existingToken.User,
            rotationResult.RawRefreshToken,
            rotationResult.ExpiresAtUtc,
            utcNow);
    }

    public async Task LogoutAsync(
        LogoutRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return;
        }

        var tokenHash = _refreshTokenService.HashRefreshToken(request.RefreshToken.Trim());
        var existingToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);

        if (existingToken is null || existingToken.IsRevoked)
        {
            return;
        }

        await _refreshTokenRepository.TryRevokeTokenAsync(existingToken.Id, DateTime.UtcNow, cancellationToken);
    }

    public async Task ChangePasswordAsync(
        int userId,
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await _userRepository.GetByIdWithRolesForUpdateAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedException("User account is inactive or no longer exists.");
        }

        if (string.IsNullOrWhiteSpace(request.CurrentPassword) ||
            !_passwordService.VerifyPassword(user, request.CurrentPassword, out _))
        {
            throw new BadRequestException("Current password is incorrect.");
        }

        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
        {
            throw new BadRequestException("New password and confirmation password do not match.");
        }

        if (string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
        {
            throw new BadRequestException("New password must be different from your current password.");
        }

        _passwordService.ValidatePasswordComplexity(request.NewPassword);

        user.PasswordHash = _passwordService.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;

        await _userRepository.SaveChangesAsync(cancellationToken);

        await _refreshTokenRepository.RevokeAllActiveTokensForUserAsync(
            user.Id,
            DateTime.UtcNow,
            cancellationToken);
    }

    private async Task HandleRefreshTokenReuseAsync(
        int userId,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        await _refreshTokenRepository.RevokeAllActiveTokensForUserAsync(userId, utcNow, cancellationToken);
        _logger.LogWarning(
            "Refresh token reuse or concurrent replay detected for user ID {UserId}. All active refresh tokens revoked.",
            userId);
    }

    private LoginResponseDto BuildAuthResponse(
        User user,
        string rawRefreshToken,
        DateTime refreshTokenExpiresAtUtc,
        DateTime utcNow)
    {
        var accessToken = _jwtTokenService.GenerateAccessToken(user);
        var roles = (user.UserRoles ?? Enumerable.Empty<UserRole>())
            .Where(ur => ur is not null && ur.Role is not null && !string.IsNullOrWhiteSpace(ur.Role.Name))
            .Select(ur => ur.Role!.Name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new LoginResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = rawRefreshToken,
            TokenType = "Bearer",
            ExpiresIn = _jwtSettings.AccessTokenExpirationMinutes * 60,
            AccessTokenExpiresAtUtc = utcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            RefreshTokenExpiresAtUtc = refreshTokenExpiresAtUtc,
            User = new AuthenticatedUserDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                EmployeeId = user.EmployeeId,
                MustChangePassword = user.MustChangePassword,
                Roles = roles
            }
        };
    }
}
