using MongoDB.Driver;
using Portfolio.Models.Domain;

namespace Portfolio.Services.Interfaces;

public interface IMongoDbContext
{
    IMongoDatabase Database { get; }
    IMongoCollection<AdminUser> AdminUsers { get; }
    IMongoCollection<PortfolioSettings> Settings { get; }
    IMongoCollection<SkillItem> Skills { get; }
    IMongoCollection<ProjectItem> Projects { get; }
    IMongoCollection<CertificateItem> Certificates { get; }
    IMongoCollection<SocialLink> SocialLinks { get; }
    IMongoCollection<ContactMessage> ContactMessages { get; }
    IMongoCollection<CvDocument> CvDocuments { get; }
    IMongoCollection<VisitorLog> VisitorLogs { get; }
    IMongoCollection<SecurityAuditLog> SecurityLogs { get; }
}
