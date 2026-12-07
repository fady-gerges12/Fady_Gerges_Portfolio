using Portfolio.Services.Interfaces;

namespace Portfolio.Middleware;

public class AdminRouteMaskingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _adminSecret;

    public AdminRouteMaskingMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        var adminSecret = configuration["ADMIN_ROUTE_SECRET"];
        _adminSecret = string.IsNullOrWhiteSpace(adminSecret)
            ? throw new InvalidOperationException("ADMIN_ROUTE_SECRET must be configured.")
            : adminSecret;
    }

    public async Task InvokeAsync(HttpContext context, ISecurityLogger securityLogger, IEmailNotificationService emailService)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        // Block & disguise conventional admin probes (return 404)
        var blockedProbes = new[] { "/admin", "/administrator", "/wp-admin", "/login", "/dashboard", "/cpanel" };
        foreach (var probe in blockedProbes)
        {
            if (path.Equals(probe, StringComparison.OrdinalIgnoreCase) || 
                path.StartsWith(probe + "/", StringComparison.OrdinalIgnoreCase))
            {
                var ip = context.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
                await securityLogger.LogAsync("ProbeAttempt", ip, context.Request.Headers.UserAgent.ToString(), 
                    $"Probed protected route: {path}");
                
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                await context.Response.WriteAsync("404 Not Found");
                return;
            }
        }

        // If request path begins with the configured secret prefix e.g. /<ADMIN_ROUTE_SECRET>
        var secretPrefix = "/" + _adminSecret;
        if (path.StartsWith(secretPrefix, StringComparison.OrdinalIgnoreCase))
        {
            // Rewrite path to internal /Admin... controller route
            var subPath = path[secretPrefix.Length..];
            if (string.IsNullOrEmpty(subPath) || subPath == "/")
            {
                subPath = "/Dashboard";
            }

            // Check if user is logging in
            if (subPath.Equals("/login", StringComparison.OrdinalIgnoreCase))
            {
                context.Request.Path = "/Account/Login";
            }
            else
            {
                context.Request.Path = "/Admin" + subPath;
            }
        }
        else if (path.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase))
        {
            // Direct call to /Admin without secret prefix must return 404
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsync("404 Not Found");
            return;
        }

        await _next(context);
    }
}
