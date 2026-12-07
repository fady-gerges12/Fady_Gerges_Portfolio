using MongoDB.Bson.Serialization.Attributes;

namespace Portfolio.Models.Domain;

public class SocialLink : BaseEntity
{
    [BsonElement("platform")]
    public string Platform { get; set; } = string.Empty; // GitHub, LinkedIn, WhatsApp, Telegram, Facebook, etc.

    [BsonElement("url")]
    public string Url { get; set; } = string.Empty;

    [BsonElement("iconClass")]
    public string IconClass { get; set; } = "fa-brands fa-globe";

    [BsonElement("displayOrder")]
    public int DisplayOrder { get; set; } = 0;

    [BsonElement("isActive")]
    public bool IsActive { get; set; } = true;
}
