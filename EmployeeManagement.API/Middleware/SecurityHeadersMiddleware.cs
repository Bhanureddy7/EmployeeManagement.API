namespace EmployeeManagement.API.Middleware;

public class SecurityHeadersMiddleware
{
    private const string PermissionsPolicyValue =
        "accelerometer=(), camera=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=()";

    private const string ApiContentSecurityPolicyValue =
        "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

    private const string SwaggerContentSecurityPolicyValue =
        "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self' data:; frame-ancestors 'none'";

    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var isSwagger = context.Request.Path.StartsWithSegments("/swagger");
        ApplySecurityHeaders(context.Response.Headers, isSwagger);

        context.Response.OnStarting(static state =>
        {
            var (response, swagger) = ((HttpResponse, bool))state;
            ApplySecurityHeaders(response.Headers, swagger);
            RemoveServerDisclosureHeaders(response.Headers);
            return Task.CompletedTask;
        }, (context.Response, isSwagger));

        await _next(context);
    }

    private static void ApplySecurityHeaders(IHeaderDictionary headers, bool isSwagger)
    {
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = PermissionsPolicyValue;
        headers["Content-Security-Policy"] = isSwagger
            ? SwaggerContentSecurityPolicyValue
            : ApiContentSecurityPolicyValue;
    }

    private static void RemoveServerDisclosureHeaders(IHeaderDictionary headers)
    {
        headers.Remove("Server");
        headers.Remove("X-Powered-By");
        headers.Remove("X-AspNet-Version");
    }
}
