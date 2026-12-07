using System.ComponentModel.DataAnnotations;
using CrowdfundingPlatform.Models.Entities;
using CrowdfundingPlatform.Models.Enums;

namespace CrowdfundingPlatform.Models.ViewModels;

public class CreateProjectViewModel
{
    [Required(ErrorMessage = "Введіть назву проєкту")]
    [StringLength(120, ErrorMessage = "Назва не повинна перевищувати 120 символів")]
    [Display(Name = "Назва проєкту")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введіть опис проєкту")]
    [StringLength(4000, ErrorMessage = "Опис не повинен перевищувати 4000 символів")]
    [Display(Name = "Опис")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Вкажіть цільову суму")]
    [Range(1, 100_000_000, ErrorMessage = "Цільова сума повинна бути від 1 грн")]
    [Display(Name = "Цільова сума")]
    public decimal GoalAmount { get; set; }

    [Display(Name = "Валюта")]
    public Currency Currency { get; set; } = Currency.UAH;

    [Display(Name = "Модель фінансування")]
    public FundingModel FundingModel { get; set; } = FundingModel.AllOrNothing;

    [Required(ErrorMessage = "Оберіть категорію")]
    [Display(Name = "Категорія")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Вкажіть термін збору")]
    [Range(7, 90, ErrorMessage = "Термін збору: від 7 до 90 днів")]
    [Display(Name = "Термін збору (днів)")]
    public int DurationDays { get; set; } = 30;
}

public class ProjectListViewModel
{
    public IEnumerable<Project> Projects { get; set; } = new List<Project>();
    public IEnumerable<Category> Categories { get; set; } = new List<Category>();
    public int? SelectedCategoryId { get; set; }
    public string? SearchQuery { get; set; }
}

public class CreateRewardViewModel
{
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Введіть назву винагороди")]
    [StringLength(100, ErrorMessage = "Не більше 100 символів")]
    [Display(Name = "Назва")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введіть опис")]
    [StringLength(500, ErrorMessage = "Не більше 500 символів")]
    [Display(Name = "Опис")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Вкажіть мінімальну суму")]
    [Range(1, 100_000_000, ErrorMessage = "Мінімальна сума повинна бути більше 0")]
    [Display(Name = "Мінімальна сума внеску")]
    public decimal MinAmount { get; set; }

    [Display(Name = "Потребує доставки?")]
    public bool RequiresDelivery { get; set; }

    [Display(Name = "Обмеження кількості")]
    public int? QuantityLimit { get; set; }

    [Display(Name = "Орієнтовна дата доставки")]
    [DataType(DataType.Date)]
    public DateTime? EstimatedDeliveryDate { get; set; }
}