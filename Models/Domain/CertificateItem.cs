using MongoDB.Bson.Serialization.Attributes;

namespace Portfolio.Models.Domain;

public class CertificateItem : BaseEntity
{
    [BsonElement("title")]
    public string Title { get; set; } = string.Empty;

    [BsonElement("issuingOrganization")]
    public string IssuingOrganization { get; set; } = string.Empty;

    [BsonElement("issueDate")]
    public DateTime IssueDate { get; set; } = DateTime.UtcNow;

    [BsonElement("credentialId")]
    public string? CredentialId { get; set; }

    [BsonElement("verificationUrl")]
    public string? VerificationUrl { get; set; }

    [BsonElement("imageUrl")]
    public string ImageUrl { get; set; } = "/images/certificates/default.png";

    [BsonElement("pdfUrl")]
    public string? PdfUrl { get; set; }

    [BsonElement("displayOrder")]
    public int DisplayOrder { get; set; } = 0;

    [BsonElement("isVisible")]
    public bool IsVisible { get; set; } = true;
}
