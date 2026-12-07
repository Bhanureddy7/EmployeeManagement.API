namespace EmployeeManagement.API.Middleware;

public class SecurityHeadersMiddleware
{
    private const string PermissionsPolicyValue =
        "accelerometer=(), camera=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=()";

    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        ApplySecurityHeaders(context.Response.Headers);

        context.Response.OnStarting(static state =>
        {
            var response = (HttpResponse)state;
            ApplySecurityHeaders(response.Headers);
            RemoveServerDisclosureHeaders(response.Headers);
            return Task.CompletedTask;
        }, context.Response);

        await _next(context);
    }

    private static void ApplySecurityHeaders(IHeaderDictionary headers)
    {
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = PermissionsPolicyValue;
    }

    private static void RemoveServerDisclosureHeaders(IHeaderDictionary headers)
    {
        headers.Remove("Server");
        headers.Remove("X-Powered-By");
        headers.Remove("X-AspNet-Version");
    }
}
