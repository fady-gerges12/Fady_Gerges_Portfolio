using MongoDB.Bson.Serialization.Attributes;

namespace Portfolio.Models.Domain;

[BsonIgnoreExtraElements]
public class CvDocument : BaseEntity
{
    [BsonElement("documentType")]
    public string DocumentType { get; set; } = "CV"; // "CV" or "Resume"

    [BsonElement("fileName")]
    public string FileName { get; set; } = string.Empty;

    [BsonElement("originalFileName")]
    public string OriginalFileName { get; set; } = string.Empty;

    [BsonElement("fileSizeBytes")]
    public long FileSizeBytes { get; set; }

    [BsonElement("isCurrent")]
    public bool IsCurrent { get; set; } = true;

    [BsonElement("downloadCount")]
    public int DownloadCount { get; set; } = 0;
}
