using CrowdfundingPlatform.Data;
using CrowdfundingPlatform.Models.Entities;
using CrowdfundingPlatform.Models.Enums;
using CrowdfundingPlatform.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CrowdfundingPlatform.Controllers;

public class ProjectsController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProjectsController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // каталог проєктів з фільтрацією
    public async Task<IActionResult> Index(int? categoryId, string? search)
    {
        var query = _context.Projects
            .Include(p => p.Category)
            .Include(p => p.Author)
            .Where(p => p.Status == ProjectStatus.Active || p.Status == ProjectStatus.Successful || p.Status == ProjectStatus.Failed)
            .AsQueryable();

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p => p.Title.Contains(search) || p.Description.Contains(search));
        }

        var model = new ProjectListViewModel
        {
            Projects = await query.OrderByDescending(p => p.CreatedAt).ToListAsync(),
            Categories = await _context.Categories.ToListAsync(),
            SelectedCategoryId = categoryId,
            SearchQuery = search
        };

        return View(model);
    }

    // детальна сторінка проєкту
    public async Task<IActionResult> Details(int id)
    {
        var project = await _context.Projects
            .Include(p => p.Category)
            .Include(p => p.Author)
            .Include(p => p.Rewards)
                .ThenInclude(r => r.Contributions)
            .Include(p => p.Updates.OrderByDescending(u => u.PublishedDate))
            .Include(p => p.Contributions)
            .Include(p => p.ModerationHistory.OrderByDescending(m => m.DecisionDate))
                .ThenInclude(m => m.Moderator)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null) return NotFound();

        // публічні статуси: active, successful, failed
        var publicStatuses = new[] { ProjectStatus.Active, ProjectStatus.Successful, ProjectStatus.Failed };
        if (!publicStatuses.Contains(project.Status))
        {
            var currentUser = await _userManager.GetUserAsync(User);
            bool isAuthor = currentUser != null && currentUser.Id == project.AuthorId;
            bool isStaff = User.IsInRole("Admin") || User.IsInRole("Moderator");

            if (!isAuthor && !isStaff)
            {
                return NotFound();
            }
        }

        return View(project);
    }

    // створення проєкту
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Categories = await _context.Categories.ToListAsync();
        return View(new CreateProjectViewModel());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateProjectViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _context.Categories.ToListAsync();
            return View(model);
        }

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null) return Unauthorized();

        var project = new Project
        {
            Title = model.Title,
            Description = model.Description,
            GoalAmount = model.GoalAmount,
            Currency = model.Currency,
            FundingModel = model.FundingModel,
            CategoryId = model.CategoryId,
            DurationDays = model.DurationDays,
            AuthorId = currentUser.Id,
            Status = ProjectStatus.Draft,
            CreatedAt = DateTime.UtcNow
        };

        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = project.Id });
    }

    // редагування проєкту
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var project = await _context.Projects.FindAsync(id);
        if (project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null || project.AuthorId != currentUser.Id) return Forbid();

        bool canEditAll = project.Status is ProjectStatus.Draft or ProjectStatus.NeedsRevision;
        bool canEditLimited = project.Status is ProjectStatus.AwaitingStart or ProjectStatus.Active;

        if (!canEditAll && !canEditLimited)
        {
            TempData["ErrorMessage"] = "Редагування проєкту в поточному статусі заборонено.";
            return RedirectToAction(nameof(Details), new { id });
        }

        ViewBag.Categories = await _context.Categories.ToListAsync();

        var model = new EditProjectViewModel
        {
            Id = project.Id,
            Title = project.Title,
            Description = project.Description,
            GoalAmount = project.GoalAmount,
            Currency = project.Currency,
            FundingModel = project.FundingModel,
            CategoryId = project.CategoryId,
            DurationDays = project.DurationDays,
            Status = project.Status,
            CanEditFinancials = canEditAll
        };

        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditProjectViewModel model)
    {
        var project = await _context.Projects.FindAsync(model.Id);
        if (project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null || project.AuthorId != currentUser.Id) return Forbid();

        bool canEditAll = project.Status is ProjectStatus.Draft or ProjectStatus.NeedsRevision;
        bool canEditLimited = project.Status is ProjectStatus.AwaitingStart or ProjectStatus.Active;

        if (!canEditAll && !canEditLimited)
        {
            TempData["ErrorMessage"] = "Редагування проєкту в поточному статусі заборонено.";
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _context.Categories.ToListAsync();
            model.CanEditFinancials = canEditAll;
            model.Status = project.Status;
            return View(model);
        }

        project.Title = model.Title;
        project.Description = model.Description;
        project.CategoryId = model.CategoryId;

        if (canEditAll)
        {
            project.GoalAmount = model.GoalAmount;
            project.Currency = model.Currency;
            project.FundingModel = model.FundingModel;
            project.DurationDays = model.DurationDays;
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Зміни до проєкту успішно збережено!";
        return RedirectToAction(nameof(Details), new { id = project.Id });
    }

    // видалення проєкту
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var project = await _context.Projects
            .Include(p => p.Contributions)
            .Include(p => p.Rewards)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null || project.AuthorId != currentUser.Id) return Forbid();

        if (project.Status is not (ProjectStatus.Draft or ProjectStatus.NeedsRevision))
        {
            TempData["ErrorMessage"] = "Видалити можна лише чернетку або проєкт на доопрацюванні.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (project.Contributions.Any())
        {
            TempData["ErrorMessage"] = "Неможливо видалити проєкт, до якого вже є внески.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _context.Rewards.RemoveRange(project.Rewards);
        _context.Projects.Remove(project);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Проєкт успішно видалено.";
        return RedirectToAction(nameof(Index));
    }

    // подання проєкту на модерацію
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitForModeration(int id)
    {
        var project = await _context.Projects.FindAsync(id);
        if (project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (project.AuthorId != currentUser?.Id) return Forbid();

        try
        {
            project.SubmitForModeration();
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Проєкт успішно відправлено на модерацію!";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = project.Id });
    }
    
    // додавання винагороди
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> AddReward(int id)
    {
        var project = await _context.Projects.FindAsync(id);
        if (project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (project.AuthorId != currentUser?.Id) return Forbid();

        var allowedStatuses = new[] { ProjectStatus.Draft, ProjectStatus.NeedsRevision, ProjectStatus.AwaitingStart, ProjectStatus.Active };
        if (!allowedStatuses.Contains(project.Status))
        {
            TempData["ErrorMessage"] = "Додавати винагороди можна лише до проєктів зі статусом Чернетка, На доопрацюванні або Активний.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new CreateRewardViewModel { ProjectId = id };
        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReward(CreateRewardViewModel model)
    {
        var project = await _context.Projects.FindAsync(model.ProjectId);
        if (project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (project.AuthorId != currentUser?.Id) return Forbid();

        var allowedStatuses = new[] { ProjectStatus.Draft, ProjectStatus.NeedsRevision, ProjectStatus.AwaitingStart, ProjectStatus.Active };
        if (!allowedStatuses.Contains(project.Status))
        {
            TempData["ErrorMessage"] = "Додавати винагороди можна лише до проєктів зі статусом Чернетка, На доопрацюванні або Активний.";
            return RedirectToAction(nameof(Details), new { id = model.ProjectId });
        }

        if (!ModelState.IsValid) return View(model);

        var reward = new Reward
        {
            ProjectId = model.ProjectId,
            Title = model.Title,
            Description = model.Description,
            MinAmount = model.MinAmount,
            RequiresDelivery = model.RequiresDelivery,
            QuantityLimit = model.QuantityLimit,
            EstimatedDeliveryDate = model.EstimatedDeliveryDate
        };

        _context.Rewards.Add(reward);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Винагороду успішно додано!";
        return RedirectToAction(nameof(Details), new { id = model.ProjectId });
    }

    // редагування винагороди
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> EditReward(int id)
    {
        var reward = await _context.Rewards
            .Include(r => r.Project)
            .Include(r => r.Contributions)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reward == null || reward.Project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (reward.Project.AuthorId != currentUser?.Id) return Forbid();

        var model = new EditRewardViewModel
        {
            Id = reward.Id,
            ProjectId = reward.ProjectId,
            Title = reward.Title,
            Description = reward.Description,
            MinAmount = reward.MinAmount,
            RequiresDelivery = reward.RequiresDelivery,
            QuantityLimit = reward.QuantityLimit,
            EstimatedDeliveryDate = reward.EstimatedDeliveryDate,
            HasContributions = reward.Contributions.Any()
        };

        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditReward(EditRewardViewModel model)
    {
        var reward = await _context.Rewards
            .Include(r => r.Project)
            .Include(r => r.Contributions)
            .FirstOrDefaultAsync(r => r.Id == model.Id);

        if (reward == null || reward.Project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (reward.Project.AuthorId != currentUser?.Id) return Forbid();

        if (!ModelState.IsValid)
        {
            model.HasContributions = reward.Contributions.Any();
            return View(model);
        }

        reward.Title = model.Title;
        reward.Description = model.Description;
        reward.QuantityLimit = model.QuantityLimit;
        reward.EstimatedDeliveryDate = model.EstimatedDeliveryDate;

        // якщо внесків немає, можна міняти суму та доставку
        if (!reward.Contributions.Any())
        {
            reward.MinAmount = model.MinAmount;
            reward.RequiresDelivery = model.RequiresDelivery;
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Винагороду успішно оновлено!";
        return RedirectToAction(nameof(Details), new { id = reward.ProjectId });
    }

    // видалення винагороди
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReward(int id)
    {
        var reward = await _context.Rewards
            .Include(r => r.Project)
            .Include(r => r.Contributions)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reward == null || reward.Project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (reward.Project.AuthorId != currentUser?.Id) return Forbid();

        if (reward.Contributions.Any())
        {
            TempData["ErrorMessage"] = "Неможливо видалити винагороду, на яку вже є внески.";
            return RedirectToAction(nameof(Details), new { id = reward.ProjectId });
        }

        _context.Rewards.Remove(reward);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Винагороду успішно видалено!";
        return RedirectToAction(nameof(Details), new { id = reward.ProjectId });
    }

    // додавання новини проєкту
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> AddUpdate(int id)
    {
        var project = await _context.Projects.FindAsync(id);
        if (project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (project.AuthorId != currentUser?.Id) return Forbid();

        var allowedStatuses = new[] { ProjectStatus.Active, ProjectStatus.Successful, ProjectStatus.Failed };
        if (!allowedStatuses.Contains(project.Status))
        {
            TempData["ErrorMessage"] = "Оновлення можна публікувати лише для активних або завершених проєктів.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(new CreateUpdateViewModel { ProjectId = id });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddUpdate(CreateUpdateViewModel model)
    {
        var project = await _context.Projects.FindAsync(model.ProjectId);
        if (project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (project.AuthorId != currentUser?.Id) return Forbid();

        var allowedStatuses = new[] { ProjectStatus.Active, ProjectStatus.Successful, ProjectStatus.Failed };
        if (!allowedStatuses.Contains(project.Status))
        {
            TempData["ErrorMessage"] = "Оновлення можна публікувати лише для активних або завершених проєктів.";
            return RedirectToAction(nameof(Details), new { id = model.ProjectId });
        }

        if (!ModelState.IsValid) return View(model);

        var update = new ProjectUpdate
        {
            ProjectId = model.ProjectId,
            Title = model.Title,
            Content = model.Content,
            IsSponsorsOnly = model.IsSponsorsOnly,
            PublishedDate = DateTime.UtcNow
        };

        _context.ProjectUpdates.Add(update);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Оновлення успішно опубліковано!";
        return RedirectToAction(nameof(Details), new { id = model.ProjectId });
    }

    // кабінет керування проєктом
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Manage(int id)
    {
        var project = await _context.Projects
            .Include(p => p.Category)
            .Include(p => p.Rewards)
            .Include(p => p.Updates)
            .Include(p => p.Contributions)
                .ThenInclude(c => c.Sponsor)
            .Include(p => p.Contributions)
                .ThenInclude(c => c.Reward)
            .Include(p => p.Contributions)
                .ThenInclude(c => c.DeliveryDetails)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (project.AuthorId != currentUser?.Id) return Forbid();

        var payout = await _context.Transactions
            .FirstOrDefaultAsync(t => t.ProjectId == project.Id && t.Type == TransactionType.Payout);

        var model = new ManageProjectViewModel
        {
            Project = project,
            Contributions = project.Contributions.OrderByDescending(c => c.CreatedAt),
            PayoutTransaction = payout,
            TimeRemaining = project.EndDate.HasValue ? project.EndDate.Value - DateTime.UtcNow : null
        };

        return View(model);
    }

    // дострокове закриття збору
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseEarly(int id)
    {
        var project = await _context.Projects.FindAsync(id);
        if (project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (project.AuthorId != currentUser?.Id) return Forbid();

        if (project.Status != ProjectStatus.Active || project.RaisedAmount < project.GoalAmount)
        {
            TempData["ErrorMessage"] = "Дострокове закриття можливе лише для активних проєктів, які досягли цільової суми.";
            return RedirectToAction(nameof(Manage), new { id });
        }

        project.CloseProject();

        // виплата автору
        _context.Transactions.Add(new Transaction
        {
            ProjectId = project.Id,
            Amount = project.RaisedAmount,
            Currency = project.Currency,
            Type = TransactionType.Payout,
            Status = TransactionStatus.Succeeded,
            ExternalPaymentId = $"PAYOUT-{Guid.NewGuid().ToString("N")[..8].ToUpper()}",
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Збір коштів успішно завершено достроково! Оформлено виплату.";
        return RedirectToAction(nameof(Manage), new { id });
    }

    // реєстрація номера відправки (ТТН)
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterTracking(int contributionId, string trackingNumber)
    {
        var contribution = await _context.Contributions
            .Include(c => c.Project)
            .Include(c => c.DeliveryDetails)
            .FirstOrDefaultAsync(c => c.Id == contributionId);

        if (contribution == null || contribution.Project == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (contribution.Project.AuthorId != currentUser?.Id) return Forbid();

        if (string.IsNullOrWhiteSpace(trackingNumber))
        {
            TempData["ErrorMessage"] = "Введіть номер ТТН / трек-номер.";
            return RedirectToAction(nameof(Manage), new { id = contribution.ProjectId });
        }

        if (contribution.DeliveryDetails == null)
        {
            TempData["ErrorMessage"] = "Для цього внеску немає деталей доставки.";
            return RedirectToAction(nameof(Manage), new { id = contribution.ProjectId });
        }

        contribution.DeliveryDetails.RegisterTracking(trackingNumber.Trim());
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Трек-номер {trackingNumber} успішно зареєстровано!";
        return RedirectToAction(nameof(Manage), new { id = contribution.ProjectId });
    }
}