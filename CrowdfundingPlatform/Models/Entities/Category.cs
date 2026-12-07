using System.ComponentModel.DataAnnotations;

namespace CrowdfundingPlatform.Models.Entities;

public class Category
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    [Display(Name = "Назва")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "Опис")]
    public string? Description { get; set; }

    public ICollection<Project> Projects { get; set; } = new List<Project>();
}