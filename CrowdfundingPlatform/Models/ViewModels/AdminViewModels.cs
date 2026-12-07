using System.ComponentModel.DataAnnotations;
using CrowdfundingPlatform.Models.Entities;
using CrowdfundingPlatform.Models.Enums;

namespace CrowdfundingPlatform.Models.ViewModels;

public class AdminDashboardViewModel
{
    public int Categories { get; set; }
    public int Projects { get; set; }
    public int ActiveProjects { get; set; }
    public int Rewards { get; set; }
    public int Contributions { get; set; }
    public int Users { get; set; }
    public int Updates { get; set; }
    public int Deliveries { get; set; }
    public int Transactions { get; set; }
    public int ModerationDecisions { get; set; }
    public decimal TotalRaised { get; set; }
}

public class AdminUserRowViewModel
{
    public ApplicationUser User { get; set; } = null!;
    public IList<string> Roles { get; set; } = new List<string>();
    public int ProjectsCount { get; set; }
    public int ContributionsCount { get; set; }
}

public class EditUserViewModel
{
    public string UserId { get; set; } = string.Empty;

    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Оберіть роль")]
    [Display(Name = "Роль")]
    public string SelectedRole { get; set; } = string.Empty;

    public IList<string> AvailableRoles { get; set; } = new List<string>();
    public bool IsBlocked { get; set; }
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введіть назву категорії")]
    [StringLength(60, ErrorMessage = "Не більше 60 символів")]
    [Display(Name = "Назва")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Не більше 300 символів")]
    [Display(Name = "Опис")]
    public string? Description { get; set; }
}

public class RewardFormViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }

    [Display(Name = "Проєкт")]
    public string ProjectTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введіть назву винагороди")]
    [StringLength(100, ErrorMessage = "Не більше 100 символів")]
    [Display(Name = "Назва")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Не більше 1000 символів")]
    [Display(Name = "Опис")]
    public string? Description { get; set; }

    [Range(1, 10_000_000, ErrorMessage = "Мінімальна сума повинна бути більше 0")]
    [Display(Name = "Мінімальна сума внеску")]
    public decimal MinAmount { get; set; }

    [Display(Name = "Потребує доставки?")]
    public bool RequiresDelivery { get; set; }

    [Range(0, 1_000_000, ErrorMessage = "Некоректне обмеження кількості")]
    [Display(Name = "Обмеження кількості")]
    public int? QuantityLimit { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Орієнтовна дата доставки")]
    public DateTime? EstimatedDeliveryDate { get; set; }

    [Display(Name = "Доступна")]
    public bool IsAvailable { get; set; } = true;
}

public class ContributionFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Проєкт")]
    public string ProjectTitle { get; set; } = string.Empty;

    [Display(Name = "Спонсор")]
    public string SponsorName { get; set; } = string.Empty;

    [Range(0.01, 100_000_000, ErrorMessage = "Сума повинна бути більше 0")]
    [Display(Name = "Сума")]
    public decimal Amount { get; set; }

    [Display(Name = "Валюта")]
    public Currency Currency { get; set; }

    [Display(Name = "Статус")]
    public ContributionStatus Status { get; set; }
}

public class UpdateFormViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }

    [Display(Name = "Проєкт")]
    public string ProjectTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введіть заголовок")]
    [StringLength(150, ErrorMessage = "Не більше 150 символів")]
    [Display(Name = "Заголовок")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введіть текст новини")]
    [StringLength(5000, ErrorMessage = "Не більше 5000 символів")]
    [Display(Name = "Текст")]
    public string Content { get; set; } = string.Empty;

    [Display(Name = "Тільки для спонсорів")]
    public bool IsSponsorsOnly { get; set; }
}

public class DeliveryFormViewModel
{
    public int Id { get; set; }
    public int ContributionId { get; set; }

    [Display(Name = "Внесок")]
    public string ContributionTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введіть ПІБ отримувача")]
    [StringLength(150, ErrorMessage = "Не більше 150 символів")]
    [Display(Name = "ПІБ отримувача")]
    public string RecipientFullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введіть телефон")]
    [StringLength(30, ErrorMessage = "Не більше 30 символів")]
    [Display(Name = "Телефон")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введіть місто")]
    [StringLength(80, ErrorMessage = "Не більше 80 символів")]
    [Display(Name = "Місто")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введіть адресу або відділення")]
    [StringLength(200, ErrorMessage = "Не більше 200 символів")]
    [Display(Name = "Адреса / відділення")]
    public string AddressOrBranch { get; set; } = string.Empty;

    [StringLength(60, ErrorMessage = "Не більше 60 символів")]
    [Display(Name = "ТТН / трек-номер")]
    public string? TrackingNumber { get; set; }

    [Display(Name = "Статус доставки")]
    public DeliveryStatus Status { get; set; }
}
