using System.Security.Authentication;
using MongoDB.Driver;
using Portfolio.Models.Domain;
using Portfolio.Services.Interfaces;

namespace Portfolio.Services.Implementations;

public class MongoDbContext : IMongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(IConfiguration configuration)
    {
        var connectionString = new[]
            {
                configuration.GetConnectionString("MongoDB"),
                configuration["MONGODB_CONNECTION_STRING"]
            }.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))
            ?? "mongodb://localhost:27017";

        var databaseName = new[]
            {
                configuration["MongoDB:DatabaseName"],
                configuration["MONGODB_DATABASE_NAME"]
            }.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))
            ?? "FadyPortfolioDb";

        var settings = MongoClientSettings.FromConnectionString(connectionString);
        
        // Ensure TLS 1.2 and 1.3 are enabled with Windows SChannel CRL bypass for Atlas
        if (connectionString.Contains("mongodb+srv://", StringComparison.OrdinalIgnoreCase) || 
            connectionString.Contains("ssl=true", StringComparison.OrdinalIgnoreCase) ||
            connectionString.Contains("tls=true", StringComparison.OrdinalIgnoreCase))
        {
            settings.SslSettings = new SslSettings
            {
                EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                CheckCertificateRevocation = false,
                ServerCertificateValidationCallback = (sender, certificate, chain, sslPolicyErrors) => true
            };
        }

        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(8);
        settings.ConnectTimeout = TimeSpan.FromSeconds(10);
        settings.SocketTimeout = TimeSpan.FromSeconds(20);

        var client = new MongoClient(settings);
        _database = client.GetDatabase(databaseName);
    }

    public IMongoDatabase Database => _database;
    public IMongoCollection<AdminUser> AdminUsers => _database.GetCollection<AdminUser>("AdminUsers");
    public IMongoCollection<PortfolioSettings> Settings => _database.GetCollection<PortfolioSettings>("PortfolioSettings");
    public IMongoCollection<SkillItem> Skills => _database.GetCollection<SkillItem>("Skills");
    public IMongoCollection<ProjectItem> Projects => _database.GetCollection<ProjectItem>("Projects");
    public IMongoCollection<CertificateItem> Certificates => _database.GetCollection<CertificateItem>("Certificates");
    public IMongoCollection<SocialLink> SocialLinks => _database.GetCollection<SocialLink>("SocialLinks");
    public IMongoCollection<ContactMessage> ContactMessages => _database.GetCollection<ContactMessage>("ContactMessages");
    public IMongoCollection<CvDocument> CvDocuments => _database.GetCollection<CvDocument>("CvDocuments");
    public IMongoCollection<VisitorLog> VisitorLogs => _database.GetCollection<VisitorLog>("VisitorLogs");
    public IMongoCollection<SecurityAuditLog> SecurityLogs => _database.GetCollection<SecurityAuditLog>("SecurityAuditLogs");
}
