using System.ComponentModel.DataAnnotations;

namespace CrowdfundingPlatform.Models.Entities;

public class Reward
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Range(1, 10_000_000)]
    public decimal MinAmount { get; set; }

    public bool RequiresDelivery { get; set; }
    public int? QuantityLimit { get; set; }
    public int QuantityReserved { get; set; }
    public DateTime? EstimatedDeliveryDate { get; set; }
    public bool IsAvailable { get; set; } = true;

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    public ICollection<Contribution> Contributions { get; set; } = new List<Contribution>();

    public bool Reserve(int quantity)
    {
        if (!IsAvailable || quantity <= 0)
        {
            return false;
        }
        if (QuantityLimit is int limit && QuantityReserved + quantity > limit)
        {
            return false;
        }
        QuantityReserved += quantity;
        return true;
    }

    public void Release(int quantity) =>
        QuantityReserved = Math.Max(0, QuantityReserved - quantity);
}