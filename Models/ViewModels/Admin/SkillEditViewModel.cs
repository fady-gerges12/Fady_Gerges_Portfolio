using System.ComponentModel.DataAnnotations;

namespace Portfolio.Models.ViewModels.Admin;

public class SkillEditViewModel
{
    public string? Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Category { get; set; } = "Backend";

    [Required]
    public string IconClass { get; set; } = "fa-solid fa-code";

    public int DisplayOrder { get; set; } = 0;
    public bool IsVisible { get; set; } = true;
}
