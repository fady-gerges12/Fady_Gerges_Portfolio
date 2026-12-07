using System.ComponentModel.DataAnnotations;

namespace Portfolio.Models.ViewModels.Admin;

public class ProjectEditViewModel
{
    public string? Id { get; set; }

    [Required]
    public string TitleEn { get; set; } = string.Empty;

    [Required]
    public string ShortDescriptionEn { get; set; } = string.Empty;

    public string ExistingThumbnailUrl { get; set; } = "/images/projects/default.svg";
    public IFormFile? ThumbnailFile { get; set; }

    [Required]
    public string TechnologiesCommaSeparated { get; set; } = "C#, ASP.NET Core, MongoDB";

    [Required]
    public string Category { get; set; } = "Full-Stack Web";

    public string? GitHubUrl { get; set; }
    public string? LiveDemoUrl { get; set; }

    public bool IsFeatured { get; set; } = false;
    public int DisplayOrder { get; set; } = 0;
    public bool IsPublished { get; set; } = true;
}
