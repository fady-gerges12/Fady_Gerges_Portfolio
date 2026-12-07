using Portfolio.Models.Domain;

namespace Portfolio.Models.ViewModels.Admin;

public class DashboardAnalyticsViewModel
{
    public long TotalVisits { get; set; }
    public long UniqueVisitors { get; set; }
    public long TotalProjects { get; set; }
    public long PublishedProjects { get; set; }
    public long TotalSkills { get; set; }
    public long TotalCertificates { get; set; }
    public long UnreadMessages { get; set; }
    public long CvDownloads { get; set; }
    public List<VisitorLog> RecentVisitors { get; set; } = new();
    public List<SecurityAuditLog> RecentSecurityLogs { get; set; } = new();
    public List<ContactMessage> RecentMessages { get; set; } = new();
}
