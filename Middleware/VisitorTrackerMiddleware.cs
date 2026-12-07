using Portfolio.Services.Interfaces;

namespace Portfolio.Middleware;

public class VisitorTrackerMiddleware
{
    private readonly RequestDelegate _next;

    public VisitorTrackerMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IVisitorTrackingService trackingService)
    {
        // Execute tracking in background so response latency is not blocked
        _ = trackingService.TrackVisitAsync(context);

        await _next(context);
    }
}
