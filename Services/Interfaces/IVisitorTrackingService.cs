using Portfolio.Models.Domain;

namespace Portfolio.Services.Interfaces;

public interface IVisitorTrackingService
{
    Task TrackVisitAsync(HttpContext context);
    Task<(long TotalVisits, long UniqueVisitors, List<VisitorLog> RecentVisitors)> GetAnalyticsAsync(int recentCount = 20);
}
