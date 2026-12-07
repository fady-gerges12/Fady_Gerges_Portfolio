using MongoDB.Driver;
using Portfolio.Models.Domain;
using Portfolio.Services.Interfaces;

namespace Portfolio.Services.Implementations;

public class VisitorTrackingService : IVisitorTrackingService
{
    private readonly IMongoDbContext _dbContext;
    private readonly ILogger<VisitorTrackingService> _logger;

    public VisitorTrackingService(IMongoDbContext dbContext, ILogger<VisitorTrackingService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task TrackVisitAsync(HttpContext context)
    {
        try
        {
            var path = context.Request.Path.Value ?? "/";
            // Ignore static assets, health checks, uploads
            if (path.StartsWith("/css", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/js", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/images", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/uploads", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/favicon", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var ip = context.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var anonymizedIp = MaskIp(ip);
            var userAgent = context.Request.Headers.UserAgent.ToString();
            var referrer = context.Request.Headers.Referer.ToString();

            var (browser, os, device) = ParseUserAgent(userAgent);

            var log = new VisitorLog
            {
                Timestamp = DateTime.UtcNow,
                AnonymizedIp = anonymizedIp,
                UserAgent = userAgent.Length > 250 ? userAgent[..250] : userAgent,
                Browser = browser,
                OperatingSystem = os,
                DeviceType = device,
                Path = path,
                Referrer = string.IsNullOrWhiteSpace(referrer) ? null : (referrer.Length > 200 ? referrer[..200] : referrer),
                Country = "Unknown"
            };

            await _dbContext.VisitorLogs.InsertOneAsync(log);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to record visitor log.");
        }
    }

    public async Task<(long TotalVisits, long UniqueVisitors, List<VisitorLog> RecentVisitors)> GetAnalyticsAsync(int recentCount = 20)
    {
        var totalVisits = await _dbContext.VisitorLogs.CountDocumentsAsync(_ => true);

        // Approximate unique visitors by distinct anonymized IP
        var distinctIps = await _dbContext.VisitorLogs
            .Distinct<string>("anonymizedIp", Builders<VisitorLog>.Filter.Empty)
            .ToListAsync();

        var recentVisitors = await _dbContext.VisitorLogs
            .Find(_ => true)
            .SortByDescending(v => v.Timestamp)
            .Limit(recentCount)
            .ToListAsync();

        return (totalVisits, distinctIps.Count, recentVisitors);
    }

    private static string MaskIp(string ip)
    {
        if (string.IsNullOrWhiteSpace(ip)) return "0.0.0.0";
        if (ip.Contains('.'))
        {
            var parts = ip.Split('.');
            if (parts.Length == 4)
            {
                return $"{parts[0]}.{parts[1]}.xxx.xxx";
            }
        }
        else if (ip.Contains(':'))
        {
            var parts = ip.Split(':');
            if (parts.Length > 2)
            {
                return $"{parts[0]}:{parts[1]}:xxxx:xxxx";
            }
        }
        return "xxx.xxx.xxx.xxx";
    }

    private static (string Browser, string Os, string Device) ParseUserAgent(string ua)
    {
        if (string.IsNullOrWhiteSpace(ua)) return ("Unknown", "Unknown", "Desktop");

        var browser = "Other";
        if (ua.Contains("Edg/", StringComparison.OrdinalIgnoreCase)) browser = "Edge";
        else if (ua.Contains("Chrome/", StringComparison.OrdinalIgnoreCase)) browser = "Chrome";
        else if (ua.Contains("Firefox/", StringComparison.OrdinalIgnoreCase)) browser = "Firefox";
        else if (ua.Contains("Safari/", StringComparison.OrdinalIgnoreCase) && !ua.Contains("Chrome", StringComparison.OrdinalIgnoreCase)) browser = "Safari";
        else if (ua.Contains("OPR/", StringComparison.OrdinalIgnoreCase) || ua.Contains("Opera", StringComparison.OrdinalIgnoreCase)) browser = "Opera";

        var os = "Other";
        if (ua.Contains("Windows", StringComparison.OrdinalIgnoreCase)) os = "Windows";
        else if (ua.Contains("Macintosh", StringComparison.OrdinalIgnoreCase) || ua.Contains("Mac OS", StringComparison.OrdinalIgnoreCase)) os = "macOS";
        else if (ua.Contains("Android", StringComparison.OrdinalIgnoreCase)) os = "Android";
        else if (ua.Contains("iPhone", StringComparison.OrdinalIgnoreCase) || ua.Contains("iPad", StringComparison.OrdinalIgnoreCase)) os = "iOS";
        else if (ua.Contains("Linux", StringComparison.OrdinalIgnoreCase)) os = "Linux";

        var device = "Desktop";
        if (ua.Contains("Mobile", StringComparison.OrdinalIgnoreCase) || ua.Contains("Android", StringComparison.OrdinalIgnoreCase) || ua.Contains("iPhone", StringComparison.OrdinalIgnoreCase))
        {
            device = "Mobile";
        }
        else if (ua.Contains("iPad", StringComparison.OrdinalIgnoreCase) || ua.Contains("Tablet", StringComparison.OrdinalIgnoreCase))
        {
            device = "Tablet";
        }

        return (browser, os, device);
    }
}
