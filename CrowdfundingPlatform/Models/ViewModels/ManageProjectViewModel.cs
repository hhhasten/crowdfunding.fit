using CrowdfundingPlatform.Models.Entities;

namespace CrowdfundingPlatform.Models.ViewModels;

public class ManageProjectViewModel
{
    public Project Project { get; set; } = null!;
    public IEnumerable<Contribution> Contributions { get; set; } = new List<Contribution>();
    public Transaction? PayoutTransaction { get; set; }
    public TimeSpan? TimeRemaining { get; set; }
}
