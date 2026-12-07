using Portfolio.Models.Domain;
using Portfolio.Services.Interfaces;

namespace Portfolio.Services.Implementations;

public class SecurityLogger : ISecurityLogger
{
    private readonly IMongoDbContext _dbContext;
    private readonly ILogger<SecurityLogger> _logger;

    public SecurityLogger(IMongoDbContext dbContext, ILogger<SecurityLogger> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task LogAsync(string eventName, string ipAddress, string userAgent, string details, string? attemptedEmail = null)
    {
        try
        {
            var log = new SecurityAuditLog
            {
                Event = eventName,
                IpAddress = ipAddress,
                UserAgent = userAgent.Length > 250 ? userAgent[..250] : userAgent,
                Details = details,
                AttemptedEmail = attemptedEmail,
                Timestamp = DateTime.UtcNow
            };

            await _dbContext.SecurityLogs.InsertOneAsync(log);
            _logger.LogWarning("Security Event: {Event} from {IP} - {Details}", eventName, ipAddress, details);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist security audit log.");
        }
    }
}
