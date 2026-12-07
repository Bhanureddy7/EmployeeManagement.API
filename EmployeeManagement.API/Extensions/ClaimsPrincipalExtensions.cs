using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EmployeeManagement.BusinessLogic.Exceptions;

namespace EmployeeManagement.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetRequiredUserId(this ClaimsPrincipal principal)
    {
        var rawUserId =
            principal.FindFirstValue(ClaimTypes.NameIdentifier) ??
            principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(rawUserId, out var userId) || userId <= 0)
        {
            throw new UnauthorizedException("Authenticated user identity is missing.");
        }

        return userId;
    }

    public static bool HasCompanyWideAccess(this ClaimsPrincipal principal)
    {
        return principal.IsInRole("Admin") || principal.IsInRole("HR");
    }

    public static bool CanAccessDirectReports(this ClaimsPrincipal principal)
    {
        return principal.HasCompanyWideAccess() || principal.IsInRole("Manager");
    }
}
