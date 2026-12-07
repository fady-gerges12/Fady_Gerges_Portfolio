using MongoDB.Bson.Serialization.Attributes;

namespace Portfolio.Models.Domain;

public class AdminUser : BaseEntity
{
    [BsonElement("email")]
    public string Email { get; set; } = "fadyjrjs891@gmail.com";

    [BsonElement("passwordHash")]
    public string PasswordHash { get; set; } = string.Empty;

    [BsonElement("fullName")]
    public string FullName { get; set; } = "Fady Girgis Youssef";

    [BsonElement("securityStamp")]
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

    [BsonElement("lastLoginDate")]
    public DateTime? LastLoginDate { get; set; }

    [BsonElement("lastKnownIp")]
    public string? LastKnownIp { get; set; }

    [BsonElement("failedLoginAttempts")]
    public int FailedLoginAttempts { get; set; } = 0;

    [BsonElement("lockoutEndUtc")]
    public DateTime? LockoutEndUtc { get; set; }
}
