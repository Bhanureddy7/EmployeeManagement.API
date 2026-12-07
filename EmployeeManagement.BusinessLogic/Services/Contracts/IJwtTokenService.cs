using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Services.Contracts;

public interface IJwtTokenService
{
    /// <summary>
    /// Generates a signed JWT access token for the specified user.
    /// Callers must eagerly load <see cref="User.UserRoles"/> and each <see cref="UserRole.Role"/>
    /// before invoking this method so role claims are included in the token.
    /// </summary>
    string GenerateAccessToken(User user);
}
