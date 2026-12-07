using CrowdfundingPlatform.Models.Entities;

namespace CrowdfundingPlatform.Models.ViewModels;

public class ProfileViewModel
{
    public ApplicationUser User { get; set; } = null!;
    public IEnumerable<Project> MyProjects { get; set; } = new List<Project>();
    public IEnumerable<Contribution> MyContributions { get; set; } = new List<Contribution>();
}