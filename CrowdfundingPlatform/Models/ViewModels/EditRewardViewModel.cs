using System.ComponentModel.DataAnnotations;

namespace CrowdfundingPlatform.Models.ViewModels;

public class EditRewardViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Введіть назву винагороди")]
    [StringLength(100)]
    [Display(Name = "Назва")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Опис")]
    public string Description { get; set; } = string.Empty;

    [Range(1, 10_000_000)]
    [Display(Name = "Мінімальна сума внеску")]
    public decimal MinAmount { get; set; }

    [Display(Name = "Потребує доставки?")]
    public bool RequiresDelivery { get; set; }

    [Display(Name = "Обмеження кількості")]
    public int? QuantityLimit { get; set; }

    [Display(Name = "Орієнтовна дата доставки")]
    [DataType(DataType.Date)]
    public DateTime? EstimatedDeliveryDate { get; set; }

    public bool HasContributions { get; set; }
}
