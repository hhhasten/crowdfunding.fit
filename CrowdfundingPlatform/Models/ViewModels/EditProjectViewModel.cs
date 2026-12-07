using System.ComponentModel.DataAnnotations;
using CrowdfundingPlatform.Models.Enums;

namespace CrowdfundingPlatform.Models.ViewModels;

public class EditProjectViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введіть назву проєкту")]
    [StringLength(120)]
    [Display(Name = "Назва проєкту")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введіть опис проєкту")]
    [StringLength(4000)]
    [Display(Name = "Опис")]
    public string Description { get; set; } = string.Empty;

    [Range(1, 100_000_000)]
    [Display(Name = "Цільова сума")]
    public decimal GoalAmount { get; set; }

    [Display(Name = "Валюта")]
    public Currency Currency { get; set; }

    [Display(Name = "Модель фінансування")]
    public FundingModel FundingModel { get; set; }

    [Required(ErrorMessage = "Оберіть категорію")]
    [Display(Name = "Категорія")]
    public int CategoryId { get; set; }

    [Range(7, 90)]
    [Display(Name = "Термін збору (днів)")]
    public int DurationDays { get; set; }

    public ProjectStatus Status { get; set; }
    public bool CanEditFinancials { get; set; }
}
