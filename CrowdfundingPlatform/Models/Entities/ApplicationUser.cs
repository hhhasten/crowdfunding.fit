using Microsoft.AspNetCore.Identity;

namespace CrowdfundingPlatform.Models.Entities;

public class ApplicationUser : IdentityUser
{
    public string? AvatarUrl { get; set; }
    public bool IsBlocked { get; set; }
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    public ICollection<Project> CreatedProjects { get; set; } = new List<Project>();
    public ICollection<Contribution> Contributions { get; set; } = new List<Contribution>();

    public void Block() => IsBlocked = true;
    public void Unblock() => IsBlocked = false;
}   