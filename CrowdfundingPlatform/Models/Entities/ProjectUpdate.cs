namespace CrowdfundingPlatform.Models.Entities;

public class ProjectUpdate
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsSponsorsOnly { get; set; }
    public DateTime PublishedDate { get; set; } = DateTime.UtcNow;

    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;
}