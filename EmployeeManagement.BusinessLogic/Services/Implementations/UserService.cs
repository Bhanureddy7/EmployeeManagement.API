using EmployeeManagement.BusinessLogic.Exceptions;
using EmployeeManagement.BusinessLogic.Helpers;
using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Users;
using EmployeeManagement.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.BusinessLogic.Services.Implementations;

public class UserService : IUserService
{
    public const int DefaultPageNumber = 1;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordService _passwordService;

    public UserService(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IEmployeeRepository employeeRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IPasswordService passwordService)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _employeeRepository = employeeRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordService = passwordService;
    }

    public async Task<PagedResult<UserResponseDto>> GetPagedUsersAsync(
        int adminUserId,
        UserQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default)
    {
        await EnsureAdminUserAsync(adminUserId, cancellationToken);

        var normalized = NormalizeQueryParameters(queryParameters);
        var pagedUsers = await _userRepository.GetPagedWithDetailsAsync(normalized, cancellationToken);

        return new PagedResult<UserResponseDto>
        {
            Items = pagedUsers.Items.Select(MapToResponseDto).ToList(),
            PageNumber = pagedUsers.PageNumber,
            PageSize = pagedUsers.PageSize,
            TotalCount = pagedUsers.TotalCount
        };
    }

    public async Task<UserResponseDto> GetUserByIdAsync(
        int adminUserId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        await EnsureAdminUserAsync(adminUserId, cancellationToken);

        var user = await _userRepository.GetByIdWithDetailsAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new NotFoundException($"User with ID {userId} was not found.");
        }

        return MapToResponseDto(user);
    }

    public async Task<IReadOnlyList<RoleOptionDto>> GetAllRolesAsync(
        int adminUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureAdminUserAsync(adminUserId, cancellationToken);

        var roles = await _roleRepository.GetAllOrderedAsync(cancellationToken);
        return roles
            .Select(r => new RoleOptionDto
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description
            })
            .ToList();
    }

    public async Task<UserResponseDto> CreateUserAsync(
        int adminUserId,
        CreateUserRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureAdminUserAsync(adminUserId, cancellationToken);

        var username = (request.Username ?? string.Empty).Trim();
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();

        ValidateIdentityFields(username, email);

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            throw new BadRequestException("Password must be at least 8 characters long.");
        }

        await EnsureUniqueIdentityAsync(username, email, excludeUserId: null, cancellationToken);
        await ValidateEmployeeLinkAsync(request.EmployeeId, excludeUserId: null, cancellationToken);
        var roles = await ValidateAndLoadRolesAsync(request.RoleIds, cancellationToken);

        var newUser = new User
        {
            Username = username,
            Email = email,
            EmployeeId = request.EmployeeId!.Value,
            IsActive = request.IsActive
        };

        newUser.PasswordHash = _passwordService.HashPassword(newUser, request.Password);
        newUser.UserRoles = roles
            .Select(r => new UserRole { RoleId = r.Id })
            .ToList();

        await _userRepository.AddAsync(newUser, cancellationToken);
        await SaveUserChangesAsync(cancellationToken);

        var created = await _userRepository.GetByIdWithDetailsAsync(newUser.Id, cancellationToken) ?? newUser;
        return MapToResponseDto(created);
    }

    public async Task<UserResponseDto> UpdateUserAsync(
        int adminUserId,
        int userId,
        UpdateUserRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureAdminUserAsync(adminUserId, cancellationToken);

        var existingUser = await _userRepository.GetByIdWithRolesForUpdateAsync(userId, cancellationToken);
        if (existingUser is null)
        {
            throw new NotFoundException($"User with ID {userId} was not found.");
        }

        var username = (request.Username ?? string.Empty).Trim();
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var isActive = request.IsActive ?? existingUser.IsActive;

        ValidateIdentityFields(username, email);
        await EnsureUniqueIdentityAsync(username, email, excludeUserId: userId, cancellationToken);
        await ValidateEmployeeLinkAsync(request.EmployeeId, excludeUserId: userId, cancellationToken);
        var roles = await ValidateAndLoadRolesAsync(request.RoleIds, cancellationToken);

        if (userId == adminUserId)
        {
            if (!isActive)
            {
                throw new BadRequestException("You cannot deactivate your own account.");
            }

            var hasAdminRole = roles.Any(r =>
                string.Equals(r.Name, "Admin", StringComparison.OrdinalIgnoreCase));
            if (!hasAdminRole)
            {
                throw new BadRequestException("You cannot remove your own Admin role.");
            }
        }

        var wasActive = existingUser.IsActive;

        existingUser.Username = username;
        existingUser.Email = email;
        existingUser.EmployeeId = request.EmployeeId!.Value;
        existingUser.IsActive = isActive;

        var targetRoleIds = roles.Select(r => r.Id).ToHashSet();
        var toRemove = existingUser.UserRoles
            .Where(ur => !targetRoleIds.Contains(ur.RoleId))
            .ToList();

        foreach (var item in toRemove)
        {
            existingUser.UserRoles.Remove(item);
        }

        var existingRoleIds = existingUser.UserRoles.Select(ur => ur.RoleId).ToHashSet();
        foreach (var roleId in targetRoleIds)
        {
            if (!existingRoleIds.Contains(roleId))
            {
                existingUser.UserRoles.Add(new UserRole
                {
                    UserId = existingUser.Id,
                    RoleId = roleId
                });
            }
        }

        await SaveUserChangesAsync(cancellationToken);

        if (wasActive && !isActive)
        {
            await _refreshTokenRepository.RevokeAllActiveTokensForUserAsync(
                existingUser.Id,
                DateTime.UtcNow,
                cancellationToken);
        }

        var updated = await _userRepository.GetByIdWithDetailsAsync(existingUser.Id, cancellationToken) ?? existingUser;
        return MapToResponseDto(updated);
    }

    public async Task<UserResponseDto> SetUserStatusAsync(
        int adminUserId,
        int userId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        await EnsureAdminUserAsync(adminUserId, cancellationToken);

        if (userId == adminUserId && !isActive)
        {
            throw new BadRequestException("You cannot deactivate your own account.");
        }

        var existingUser = await _userRepository.GetByIdWithRolesForUpdateAsync(userId, cancellationToken);
        if (existingUser is null)
        {
            throw new NotFoundException($"User with ID {userId} was not found.");
        }

        var wasActive = existingUser.IsActive;
        existingUser.IsActive = isActive;

        await SaveUserChangesAsync(cancellationToken);

        if (wasActive && !isActive)
        {
            await _refreshTokenRepository.RevokeAllActiveTokensForUserAsync(
                existingUser.Id,
                DateTime.UtcNow,
                cancellationToken);
        }

        var updated = await _userRepository.GetByIdWithDetailsAsync(existingUser.Id, cancellationToken) ?? existingUser;
        return MapToResponseDto(updated);
    }

    public async Task<AdminResetPasswordResponseDto> ResetPasswordAsync(
        int adminUserId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        await EnsureAdminUserAsync(adminUserId, cancellationToken);

        if (userId == adminUserId)
        {
            throw new BadRequestException(
                "You cannot reset your own password through User Management. Use Change Password instead.");
        }

        var targetUser = await _userRepository.GetByIdWithRolesForUpdateAsync(userId, cancellationToken);
        if (targetUser is null)
        {
            throw new NotFoundException($"User with ID {userId} was not found.");
        }

        var temporaryPassword = _passwordService.GenerateTemporaryPassword();
        targetUser.PasswordHash = _passwordService.HashPassword(targetUser, temporaryPassword);
        targetUser.MustChangePassword = true;

        await SaveUserChangesAsync(cancellationToken);

        await _refreshTokenRepository.RevokeAllActiveTokensForUserAsync(
            targetUser.Id,
            DateTime.UtcNow,
            cancellationToken);

        return new AdminResetPasswordResponseDto
        {
            UserId = targetUser.Id,
            Username = targetUser.Username,
            TemporaryPassword = temporaryPassword,
            MustChangePassword = targetUser.MustChangePassword
        };
    }

    private async Task EnsureAdminUserAsync(int adminUserId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetActiveByIdWithRolesAsync(adminUserId, cancellationToken);
        if (user is null)
        {
            throw new UnauthorizedException("User account is inactive or no longer exists.");
        }

        var isAdmin = (user.UserRoles ?? Enumerable.Empty<UserRole>())
            .Any(ur =>
                ur?.Role is not null &&
                string.Equals(ur.Role.Name?.Trim(), "Admin", StringComparison.OrdinalIgnoreCase));

        if (!isAdmin)
        {
            throw new ForbiddenException("Only Admin users can manage user accounts.");
        }
    }

    private static void ValidateIdentityFields(string username, string email)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new BadRequestException("Username is required.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new BadRequestException("Email is required.");
        }
    }

    private async Task EnsureUniqueIdentityAsync(
        string username,
        string email,
        int? excludeUserId,
        CancellationToken cancellationToken)
    {
        if (await _userRepository.ExistsByUsernameAsync(username, excludeUserId, cancellationToken))
        {
            throw new ConflictException($"A user with username '{username}' already exists.");
        }

        if (await _userRepository.ExistsByEmailAsync(email, excludeUserId, cancellationToken))
        {
            throw new ConflictException($"A user with email '{email}' already exists.");
        }
    }

    private async Task ValidateEmployeeLinkAsync(
        int? employeeId,
        int? excludeUserId,
        CancellationToken cancellationToken)
    {
        if (!employeeId.HasValue || employeeId.Value <= 0)
        {
            throw new BadRequestException("Every user account must be linked to a valid employee record.");
        }

        var employee = await _employeeRepository.GetByIdAsync(employeeId.Value, cancellationToken);
        if (employee is null || employee.IsDeleted)
        {
            throw new NotFoundException($"Employee with ID {employeeId.Value} was not found.");
        }

        if (await _userRepository.ExistsByEmployeeIdAsync(employeeId.Value, excludeUserId, cancellationToken))
        {
            throw new ConflictException("This employee is already linked to another user account.");
        }
    }

    private async Task<IReadOnlyList<Role>> ValidateAndLoadRolesAsync(
        IReadOnlyList<int>? roleIds,
        CancellationToken cancellationToken)
    {
        var distinctRoleIds = (roleIds ?? Array.Empty<int>())
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        if (distinctRoleIds.Count == 0)
        {
            throw new BadRequestException("At least one valid role must be assigned.");
        }

        var roles = await _roleRepository.GetByIdsAsync(distinctRoleIds, cancellationToken);
        if (roles.Count != distinctRoleIds.Count)
        {
            throw new BadRequestException("One or more specified role IDs are invalid.");
        }

        return roles;
    }

    private async Task SaveUserChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _userRepository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (SqlExceptionHelper.TryGetSqlUniqueViolation(ex, out var sqlEx))
        {
            throw CreateUserConflictException(sqlEx!);
        }
    }

    private static ConflictException CreateUserConflictException(SqlException sqlException)
    {
        if (sqlException.Message.Contains("UX_Users_Username", StringComparison.OrdinalIgnoreCase))
        {
            return new ConflictException("A user with this username already exists.");
        }

        if (sqlException.Message.Contains("UX_Users_Email", StringComparison.OrdinalIgnoreCase))
        {
            return new ConflictException("A user with this email already exists.");
        }

        if (sqlException.Message.Contains("UX_Users_EmployeeId", StringComparison.OrdinalIgnoreCase))
        {
            return new ConflictException("This employee is already linked to another user account.");
        }

        return new ConflictException("A user with the same unique value already exists.");
    }

    private static UserQueryParametersDto NormalizeQueryParameters(UserQueryParametersDto? queryParameters)
    {
        queryParameters ??= new UserQueryParametersDto();

        if (queryParameters.PageNumber < 1)
        {
            throw new BadRequestException("PageNumber must be greater than or equal to 1.");
        }

        if (queryParameters.PageSize < 1 || queryParameters.PageSize > MaxPageSize)
        {
            throw new BadRequestException($"PageSize must be between 1 and {MaxPageSize}.");
        }

        if (!UserQueryParametersDto.IsValidSortBy(queryParameters.SortBy))
        {
            throw new BadRequestException(
                $"SortBy must be one of the following values: {string.Join(", ", UserQueryParametersDto.AllowedSortFields)}.");
        }

        if (!UserQueryParametersDto.IsValidSortOrder(queryParameters.SortOrder))
        {
            throw new BadRequestException(
                $"SortOrder must be one of the following values: {string.Join(", ", UserQueryParametersDto.AllowedSortOrders)}.");
        }

        return new UserQueryParametersDto
        {
            PageNumber = queryParameters.PageNumber,
            PageSize = queryParameters.PageSize,
            Search = string.IsNullOrWhiteSpace(queryParameters.Search) ? null : queryParameters.Search.Trim(),
            Role = string.IsNullOrWhiteSpace(queryParameters.Role) ? null : queryParameters.Role.Trim(),
            IsActive = queryParameters.IsActive,
            SortBy = string.IsNullOrWhiteSpace(queryParameters.SortBy)
                ? UserQueryParametersDto.DefaultSortBy
                : queryParameters.SortBy.Trim(),
            SortOrder = string.IsNullOrWhiteSpace(queryParameters.SortOrder)
                ? UserQueryParametersDto.DefaultSortOrder
                : queryParameters.SortOrder.Trim().ToLowerInvariant()
        };
    }

    private static UserResponseDto MapToResponseDto(User user)
    {
        var employee = user.Employee;
        var roles = (user.UserRoles ?? Enumerable.Empty<UserRole>())
            .Where(ur => ur?.Role is not null && !string.IsNullOrWhiteSpace(ur.Role.Name))
            .Select(ur => ur.Role!.Name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name)
            .ToList();

        return new UserResponseDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            IsActive = user.IsActive,
            LastLoginAt = user.LastLoginAt,
            EmployeeId = user.EmployeeId,
            EmployeeCode = employee?.EmployeeCode,
            EmployeeName = employee is null ? null : $"{employee.FirstName} {employee.LastName}".Trim(),
            Roles = roles,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }
}
