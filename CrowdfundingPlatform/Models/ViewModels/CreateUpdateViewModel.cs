using System.ComponentModel.DataAnnotations;

namespace CrowdfundingPlatform.Models.ViewModels;

public class CreateUpdateViewModel
{
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Введіть заголовок оновлення")]
    [StringLength(200)]
    [Display(Name = "Заголовок")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введіть текст оновлення")]
    [StringLength(4000)]
    [Display(Name = "Текст оновлення")]
    public string Content { get; set; } = string.Empty;

    [Display(Name = "Тільки для спонсорів")]
    public bool IsSponsorsOnly { get; set; }
}
