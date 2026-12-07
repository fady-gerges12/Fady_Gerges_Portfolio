using System.ComponentModel.DataAnnotations;

namespace Portfolio.Models.ViewModels.Admin;

public class SocialLinkEditViewModel
{
    public string? Id { get; set; }

    [Required]
    public string Platform { get; set; } = string.Empty;

    [Required]
    [Url]
    public string Url { get; set; } = string.Empty;

    [Required]
    public string IconClass { get; set; } = "fa-brands fa-globe";

    public int DisplayOrder { get; set; } = 0;
    public bool IsActive { get; set; } = true;
}
