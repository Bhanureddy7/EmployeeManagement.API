using System.Text.Json;
using EmployeeManagement.API.Extensions;
using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.API.Middleware;

public class MustChangePasswordMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly PathString[] AllowedPathsWhenPasswordChangeRequired =
    [
        "/api/auth/change-password",
        "/api/auth/logout",
        "/api/auth/refresh",
        "/api/auth/login"
    ];

    private readonly RequestDelegate _next;

    public MustChangePasswordMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IUserRepository userRepository)
    {
        if (context.User.Identity?.IsAuthenticated == true && !IsAllowedPath(context.Request.Path))
        {
            var userId = context.User.GetRequiredUserId();
            var securityStatus = await userRepository.GetSecurityStatusByIdAsync(userId, context.RequestAborted);

            if (securityStatus is null || !securityStatus.Value.IsActive)
            {
                await WriteProblemDetailsAsync(
                    context,
                    StatusCodes.Status401Unauthorized,
                    "Unauthorized",
                    "User account is inactive or no longer exists.");
                return;
            }

            if (securityStatus.Value.MustChangePassword)
            {
                await WriteProblemDetailsAsync(
                    context,
                    StatusCodes.Status403Forbidden,
                    "Password Change Required",
                    "You must change your temporary password before accessing this resource.");
                return;
            }
        }

        await _next(context);
    }

    private static bool IsAllowedPath(PathString path)
    {
        return AllowedPathsWhenPasswordChangeRequired.Any(allowed =>
            path.Equals(allowed, StringComparison.OrdinalIgnoreCase));
    }

    private static async Task WriteProblemDetailsAsync(
        HttpContext context,
        int statusCode,
        string title,
        string detail)
    {
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problemDetails.Extensions["traceId"] = context.TraceIdentifier;

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(problemDetails, JsonOptions),
            context.RequestAborted);
    }
}
