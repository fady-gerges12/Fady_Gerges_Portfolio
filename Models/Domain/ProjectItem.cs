using MongoDB.Bson.Serialization.Attributes;

namespace Portfolio.Models.Domain;

public class ProjectItem : BaseEntity
{
    [BsonElement("slug")]
    public string Slug { get; set; } = string.Empty;

    [BsonElement("title")]
    public string Title { get; set; } = string.Empty;

    [BsonElement("shortDescription")]
    public string ShortDescription { get; set; } = string.Empty;

    [BsonElement("detailedDescription")]
    public string DetailedDescription { get; set; } = string.Empty;

    [BsonElement("thumbnailUrl")]
    public string ThumbnailUrl { get; set; } = "/images/projects/default.png";

    [BsonElement("screenshotUrls")]
    public List<string> ScreenshotUrls { get; set; } = new();

    [BsonElement("technologies")]
    public List<string> Technologies { get; set; } = new();

    [BsonElement("category")]
    public string Category { get; set; } = "Full-Stack Web"; // Full-Stack Web, Backend API, Desktop, Mobile

    [BsonElement("gitHubUrl")]
    public string? GitHubUrl { get; set; }

    [BsonElement("liveDemoUrl")]
    public string? LiveDemoUrl { get; set; }

    [BsonElement("completionDate")]
    public DateTime? CompletionDate { get; set; }

    [BsonElement("isFeatured")]
    public bool IsFeatured { get; set; } = false;

    [BsonElement("displayOrder")]
    public int DisplayOrder { get; set; } = 0;

    [BsonElement("isPublished")]
    public bool IsPublished { get; set; } = true;
}
