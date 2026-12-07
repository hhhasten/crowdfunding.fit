using CrowdfundingPlatform.Models.Enums;

namespace CrowdfundingPlatform.Models.Entities;

public class Transaction
{
    public int Id { get; set; }

    public string? ExternalPaymentId { get; set; }
    public decimal Amount { get; set; }
    public Currency Currency { get; set; } = Currency.UAH;

    public TransactionType Type { get; set; } = TransactionType.Payment;
    public TransactionStatus Status { get; set; } = TransactionStatus.Processing;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int? ContributionId { get; set; }
    public Contribution? Contribution { get; set; }

    public int? ProjectId { get; set; }
    public Project? Project { get; set; }
}