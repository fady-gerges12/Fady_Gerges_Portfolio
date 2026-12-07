using MongoDB.Bson.Serialization.Attributes;

namespace Portfolio.Models.Domain;

public class VisitorLog : BaseEntity
{
    [BsonElement("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [BsonElement("anonymizedIp")]
    public string AnonymizedIp { get; set; } = string.Empty;

    [BsonElement("userAgent")]
    public string UserAgent { get; set; } = string.Empty;

    [BsonElement("browser")]
    public string Browser { get; set; } = "Unknown";

    [BsonElement("operatingSystem")]
    public string OperatingSystem { get; set; } = "Unknown";

    [BsonElement("deviceType")]
    public string DeviceType { get; set; } = "Desktop"; // Desktop, Mobile, Tablet

    [BsonElement("path")]
    public string Path { get; set; } = "/";

    [BsonElement("referrer")]
    public string? Referrer { get; set; }

    [BsonElement("country")]
    public string? Country { get; set; }
}
