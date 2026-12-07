using Portfolio.Models.Domain;

namespace Portfolio.Models.ViewModels.Public;

public class HomeViewModel
{
    public PortfolioSettings Settings { get; set; } = new();
    public List<SkillItem> Skills { get; set; } = new();
    public List<string> SkillCategories { get; set; } = new();
    public List<ProjectItem> Projects { get; set; } = new();
    public List<string> ProjectCategories { get; set; } = new();
    public List<CertificateItem> Certificates { get; set; } = new();
    public List<SocialLink> SocialLinks { get; set; } = new();
    public CvDocument? CurrentCv { get; set; }
    public CvDocument? CurrentResume { get; set; }
    public ContactFormInputModel ContactForm { get; set; } = new();
    public string CurrentCulture { get; set; } = "en";
    public bool IsRtl => CurrentCulture.StartsWith("ar", StringComparison.OrdinalIgnoreCase);
}
