using CrowdfundingPlatform.Models.Enums;

namespace CrowdfundingPlatform.Models.Entities;

public class Contribution
{
    public int Id { get; set; }

    public decimal Amount { get; set; }
    public Currency Currency { get; set; } = Currency.UAH;
    public int RewardQuantity { get; set; } = 1;

    public ContributionStatus Status { get; set; } = ContributionStatus.PendingPayment;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string SponsorId { get; set; } = null!;
    public ApplicationUser Sponsor { get; set; } = null!;

    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public int? RewardId { get; set; }
    public Reward? Reward { get; set; }

    public DeliveryDetails? DeliveryDetails { get; set; }
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    
    public void ConfirmPayment()
    {
        Status = ContributionStatus.Paid;
    }

    public void Cancel()
    {
        Status = ContributionStatus.Cancelled;
    }

    public void Refund()
    {
        Status = ContributionStatus.Refunded;
    }
}