using System.ComponentModel.DataAnnotations;

namespace Portfolio.Models.ViewModels.Admin;

public class CertificateEditViewModel
{
    public string? Id { get; set; }

    [Required]
    public string TitleEn { get; set; } = string.Empty;

    [Required]
    public string IssuingOrganization { get; set; } = string.Empty;

    public DateTime IssueDate { get; set; } = DateTime.UtcNow;
    public string? CredentialId { get; set; }
    public string? VerificationUrl { get; set; }

    public string ExistingImageUrl { get; set; } = "/images/certificates/default.png";
    public IFormFile? ImageFile { get; set; }

    public int DisplayOrder { get; set; } = 0;
    public bool IsVisible { get; set; } = true;
}
