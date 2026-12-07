using Portfolio.Models.Domain;

namespace Portfolio.Models.ViewModels.Public;

public class ProjectDetailsViewModel
{
    public ProjectItem Project { get; set; } = new();
    public List<ProjectItem> RelatedProjects { get; set; } = new();
    public string CurrentCulture { get; set; } = "en";
    public bool IsRtl => CurrentCulture.StartsWith("ar", StringComparison.OrdinalIgnoreCase);
}
