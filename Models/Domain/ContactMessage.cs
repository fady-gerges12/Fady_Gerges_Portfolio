using MongoDB.Bson.Serialization.Attributes;

namespace Portfolio.Models.Domain;

public class ContactMessage : BaseEntity
{
    [BsonElement("senderName")]
    public string SenderName { get; set; } = string.Empty;

    [BsonElement("senderEmail")]
    public string SenderEmail { get; set; } = string.Empty;

    [BsonElement("subject")]
    public string Subject { get; set; } = string.Empty;

    [BsonElement("message")]
    public string Message { get; set; } = string.Empty;

    [BsonElement("senderIpAddress")]
    public string SenderIpAddress { get; set; } = string.Empty;

    [BsonElement("isRead")]
    public bool IsRead { get; set; } = false;

    [BsonElement("isArchived")]
    public bool IsArchived { get; set; } = false;

    [BsonElement("submittedAtUtc")]
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
}
