using CrowdfundingPlatform.Models.Enums;

namespace CrowdfundingPlatform.Models.Entities;

public class ModerationDecision
{
    public int Id { get; set; }

    public ModerationVerdict Verdict { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime DecisionDate { get; set; } = DateTime.UtcNow;

    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public string ModeratorId { get; set; } = string.Empty;
    public ApplicationUser Moderator { get; set; } = null!;
}