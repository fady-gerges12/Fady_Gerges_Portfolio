using System.ComponentModel.DataAnnotations;

namespace Portfolio.Models.ViewModels.Admin;

public class HeroAboutEditViewModel
{
    [Required]
    public string FullNameEn { get; set; } = string.Empty;

    [Required]
    public string TitleEn { get; set; } = string.Empty;

    [Required]
    public string HeadlineEn { get; set; } = string.Empty;

    [Required]
    public string ShortBioEn { get; set; } = string.Empty;

    [Required]
    public string AboutMeEn { get; set; } = string.Empty;

    public string? AcademicBackgroundEn { get; set; }

    public string? ExistingAvatarUrl { get; set; }
    public IFormFile? AvatarFile { get; set; }

    public int YearsOfExperience { get; set; }
    public int CompletedProjectsCount { get; set; }

    [Required]
    [EmailAddress]
    public string PrimaryEmail { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? WhatsAppNumber { get; set; }

    public string? LocationEn { get; set; }

    public bool IsAvailableForHire { get; set; }
}
