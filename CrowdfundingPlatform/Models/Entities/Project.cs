using System.ComponentModel.DataAnnotations;
using CrowdfundingPlatform.Models.Enums;

namespace CrowdfundingPlatform.Models.Entities;

public class Project
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    [Display(Name = "Назва")]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(4000)]
    [Display(Name = "Опис")]
    public string Description { get; set; } = string.Empty;

    [Range(1, 100_000_000)]
    [Display(Name = "Цільова сума")]
    public decimal GoalAmount { get; set; }

    public decimal RaisedAmount { get; set; }
    public Currency Currency { get; set; } = Currency.UAH;
    public FundingModel FundingModel { get; set; } = FundingModel.AllOrNothing;
    public ProjectStatus Status { get; set; } = ProjectStatus.Draft;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    [Range(7, 90)]
    public int DurationDays { get; set; } = 30;

    public string AuthorId { get; set; } = string.Empty;
    public ApplicationUser? Author { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    
    public ICollection<Reward> Rewards { get; set; } = new List<Reward>();
    public ICollection<Contribution> Contributions { get; set; } = new List<Contribution>();
    public ICollection<ProjectUpdate> Updates { get; set; } = new List<ProjectUpdate>();
    public ICollection<ModerationDecision> ModerationHistory { get; set; } = new List<ModerationDecision>();
    
    public void SubmitForModeration()
    {
        if (Status is not (ProjectStatus.Draft or ProjectStatus.NeedsRevision))
        {
            throw new InvalidOperationException("Проєкт не можна подати на модерацію з поточного статусу.");
        }
        Status = ProjectStatus.UnderModeration;
    }

    public void ApplyModerationDecision(ModerationVerdict verdict)
    {
        Status = verdict switch
        {
            ModerationVerdict.Approved => ProjectStatus.AwaitingStart,
            ModerationVerdict.NeedsRevision => ProjectStatus.NeedsRevision,
            ModerationVerdict.Rejected => ProjectStatus.Blocked,
            _ => Status
        };
    }

    public void LaunchProject()
    {
        if (Status != ProjectStatus.AwaitingStart)
        {
            throw new InvalidOperationException("Не можна запустити проєкт, який не пройшов модерацію.");
        }
        
        Status = ProjectStatus.Active;
        StartDate = DateTime.UtcNow;
        EndDate = StartDate.Value.AddDays(DurationDays);
    }

    public void RegisterContribution(decimal amount)
    {
        if (Status != ProjectStatus.Active)
        {
            throw new InvalidOperationException("Внески приймаються тільки для активних проєктів.");
        }
        
        RaisedAmount += amount;
    }

    public void CloseProject()
    {
        if (Status != ProjectStatus.Active)
        {
            return;
        }

        EndDate = DateTime.UtcNow;
        if (RaisedAmount >= GoalAmount || FundingModel == FundingModel.Flexible)
        {
            Status = ProjectStatus.Successful;
        }
        else
        {
            Status = ProjectStatus.Failed;
        }
    }

    public double ProgressPercent =>
        GoalAmount == 0 ? 0 : Math.Min(100, (double)(RaisedAmount / GoalAmount * 100));
}