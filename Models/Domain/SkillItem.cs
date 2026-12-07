using MongoDB.Bson.Serialization.Attributes;

namespace Portfolio.Models.Domain;

public class SkillItem : BaseEntity
{
    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("category")]
    public string Category { get; set; } = "Backend"; // Backend, Frontend, Database, Tools, Concepts

    [BsonElement("iconClass")]
    public string IconClass { get; set; } = "fa-solid fa-code";

    [BsonElement("proficiency")]
    public int Proficiency { get; set; } = 90; // 1-100

    [BsonElement("displayOrder")]
    public int DisplayOrder { get; set; } = 0;

    [BsonElement("isVisible")]
    public bool IsVisible { get; set; } = true;
}
