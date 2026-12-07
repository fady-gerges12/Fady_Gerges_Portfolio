using MongoDB.Bson.Serialization.Attributes;

namespace Portfolio.Models.Domain;

public class SecurityAuditLog : BaseEntity
{
    [BsonElement("event")]
    public string Event { get; set; } = string.Empty; // LoginSuccess, LoginFailure, UnauthorizedAccess, PasswordChanged, SuspiciousActivity

    [BsonElement("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [BsonElement("attemptedEmail")]
    public string? AttemptedEmail { get; set; }

    [BsonElement("ipAddress")]
    public string IpAddress { get; set; } = string.Empty;

    [BsonElement("userAgent")]
    public string UserAgent { get; set; } = string.Empty;

    [BsonElement("details")]
    public string Details { get; set; } = string.Empty;
}
