using CrowdfundingPlatform.Data;
using CrowdfundingPlatform.Models;
using CrowdfundingPlatform.Models.Entities;
using CrowdfundingPlatform.Models.Enums;
using CrowdfundingPlatform.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CrowdfundingPlatform.Controllers;

// адміністративна панель: керування всіма таблицями БД
[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public AdminController(
        AppDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    // ======================= ГОЛОВНА СТОРІНКА =======================

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new AdminDashboardViewModel
        {
            Categories = await _context.Categories.CountAsync(),
            Projects = await _context.Projects.CountAsync(),
            ActiveProjects = await _context.Projects.CountAsync(p => p.Status == ProjectStatus.Active),
            Rewards = await _context.Rewards.CountAsync(),
            Contributions = await _context.Contributions.CountAsync(),
            Users = await _context.Users.CountAsync(),
            Updates = await _context.ProjectUpdates.CountAsync(),
            Deliveries = await _context.DeliveryDetails.CountAsync(),
            Transactions = await _context.Transactions.CountAsync(),
            ModerationDecisions = await _context.ModerationDecisions.CountAsync(),
            TotalRaised = await _context.Projects.SumAsync(p => p.RaisedAmount)
        };

        return View(model);
    }

    // ======================= КАТЕГОРІЇ =======================

    [HttpGet]
    public async Task<IActionResult> Categories()
    {
        var categories = await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(categories);
    }

    [HttpGet]
    public IActionResult CreateCategory() => View("CategoryForm", new CategoryFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCategory(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid) return View("CategoryForm", model);

        _context.Categories.Add(new Category
        {
            Name = model.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim()
        });
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Категорію успішно додано.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpGet]
    public async Task<IActionResult> EditCategory(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null) return NotFound();

        return View("CategoryForm", new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCategory(CategoryFormViewModel model)
    {
        var category = await _context.Categories.FindAsync(model.Id);
        if (category == null) return NotFound();

        if (!ModelState.IsValid) return View("CategoryForm", model);

        category.Name = model.Name.Trim();
        category.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Категорію успішно оновлено.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null) return NotFound();

        if (await _context.Projects.AnyAsync(p => p.CategoryId == id))
        {
            TempData["ErrorMessage"] = "Неможливо видалити категорію, до якої прив'язані проєкти.";
            return RedirectToAction(nameof(Categories));
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Категорію успішно видалено.";
        return RedirectToAction(nameof(Categories));
    }

    // ======================= ПРОЄКТИ =======================

    [HttpGet]
    public async Task<IActionResult> Projects()
    {
        var projects = await _context.Projects
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Author)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return View(projects);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProject(int id)
    {
        var project = await _context.Projects
            .Include(p => p.Rewards)
            .Include(p => p.Contributions)
            .Include(p => p.Updates)
            .Include(p => p.ModerationHistory)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null) return NotFound();

        if (project.Contributions.Any())
        {
            TempData["ErrorMessage"] = "Неможливо видалити проєкт, до якого вже є внески.";
            return RedirectToAction(nameof(Projects));
        }

        _context.Rewards.RemoveRange(project.Rewards);
        _context.ProjectUpdates.RemoveRange(project.Updates);
        _context.ModerationDecisions.RemoveRange(project.ModerationHistory);
        _context.Projects.Remove(project);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Проєкт \"{project.Title}\" успішно видалено.";
        return RedirectToAction(nameof(Projects));
    }

    // ======================= ВИНАГОРОДИ =======================

    [HttpGet]
    public async Task<IActionResult> Rewards()
    {
        // сортування виконується в пам'яті: SQLite зберігає decimal як TEXT,
        // а ORDER BY по decimal використовує культуру поточної системи й падає
        // на значеннях виду "1.0" у локалях із комою як роздільником
        var rewards = await _context.Rewards
            .AsNoTracking()
            .Include(r => r.Project)
            .Include(r => r.Contributions)
            .ToListAsync();

        rewards = rewards
            .OrderBy(r => r.ProjectId)
            .ThenBy(r => r.MinAmount)
            .ToList();

        return View(rewards);
    }

    [HttpGet]
    public async Task<IActionResult> EditReward(int id)
    {
        var reward = await _context.Rewards
            .Include(r => r.Project)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reward == null) return NotFound();

        return View("RewardForm", new RewardFormViewModel
        {
            Id = reward.Id,
            ProjectId = reward.ProjectId,
            ProjectTitle = reward.Project?.Title ?? string.Empty,
            Title = reward.Title,
            Description = reward.Description,
            MinAmount = reward.MinAmount,
            RequiresDelivery = reward.RequiresDelivery,
            QuantityLimit = reward.QuantityLimit,
            EstimatedDeliveryDate = reward.EstimatedDeliveryDate,
            IsAvailable = reward.IsAvailable
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditReward(RewardFormViewModel model)
    {
        var reward = await _context.Rewards
            .Include(r => r.Contributions)
            .FirstOrDefaultAsync(r => r.Id == model.Id);

        if (reward == null) return NotFound();

        if (!ModelState.IsValid) return View("RewardForm", model);

        if (model.QuantityLimit.HasValue && model.QuantityLimit.Value < reward.QuantityReserved)
        {
            ModelState.AddModelError(nameof(model.QuantityLimit),
                $"Ліміт не може бути меншим за вже зарезервовану кількість ({reward.QuantityReserved}).");
            return View("RewardForm", model);
        }

        reward.Title = model.Title;
        reward.Description = model.Description ?? string.Empty;
        reward.QuantityLimit = model.QuantityLimit;
        reward.EstimatedDeliveryDate = model.EstimatedDeliveryDate;
        reward.IsAvailable = model.IsAvailable;

        // якщо внесків немає, можна змінювати суму та потребу в доставці
        if (!reward.Contributions.Any())
        {
            reward.MinAmount = model.MinAmount;
            reward.RequiresDelivery = model.RequiresDelivery;
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Винагороду успішно оновлено.";
        return RedirectToAction(nameof(Rewards));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReward(int id)
    {
        var reward = await _context.Rewards
            .Include(r => r.Contributions)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reward == null) return NotFound();

        if (reward.Contributions.Any())
        {
            TempData["ErrorMessage"] = "Неможливо видалити винагороду, на яку вже є внески.";
            return RedirectToAction(nameof(Rewards));
        }

        _context.Rewards.Remove(reward);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Винагороду успішно видалено.";
        return RedirectToAction(nameof(Rewards));
    }

    // ======================= ВНЕСКИ =======================

    [HttpGet]
    public async Task<IActionResult> Contributions()
    {
        var contributions = await _context.Contributions
            .AsNoTracking()
            .Include(c => c.Project)
            .Include(c => c.Sponsor)
            .Include(c => c.Reward)
            .Include(c => c.DeliveryDetails)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return View(contributions);
    }

    [HttpGet]
    public async Task<IActionResult> EditContribution(int id)
    {
        var contribution = await _context.Contributions
            .Include(c => c.Project)
            .Include(c => c.Sponsor)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (contribution == null) return NotFound();

        return View("ContributionForm", new ContributionFormViewModel
        {
            Id = contribution.Id,
            ProjectTitle = contribution.Project?.Title ?? string.Empty,
            SponsorName = contribution.Sponsor?.UserName ?? "—",
            Amount = contribution.Amount,
            Currency = contribution.Currency,
            Status = contribution.Status
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditContribution(ContributionFormViewModel model)
    {
        var contribution = await _context.Contributions
            .Include(c => c.Project)
                .ThenInclude(p => p!.Contributions)
            .Include(c => c.Reward)
            .Include(c => c.Transactions)
            .FirstOrDefaultAsync(c => c.Id == model.Id);

        if (contribution == null) return NotFound();

        if (!ModelState.IsValid) return View("ContributionForm", model);

        var project = contribution.Project;
        if (project == null) return NotFound();

        contribution.Amount = model.Amount;
        contribution.Status = model.Status;

        // сума пов'язаних платежів синхронізується зі скоригованим внеском (Consistency)
        foreach (var payment in contribution.Transactions.Where(t => t.Type == TransactionType.Payment))
        {
            payment.Amount = model.Amount;
        }

        // зібрана сума завжди перераховується з оплачених внесків (Consistency)
        project.RaisedAmount = project.Contributions
            .Where(c => c.Status == ContributionStatus.Paid)
            .Sum(c => c.Amount);

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Внесок успішно оновлено.";
        return RedirectToAction(nameof(Contributions));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteContribution(int id)
    {
        var contribution = await _context.Contributions
            .Include(c => c.Project)
                .ThenInclude(p => p!.Contributions)
            .Include(c => c.Reward)
            .Include(c => c.DeliveryDetails)
            .Include(c => c.Transactions)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (contribution == null) return NotFound();

        var project = contribution.Project;
        if (project == null) return NotFound();

        // звільняємо зарезервовану винагороду
        if (contribution.Reward != null && contribution.RewardQuantity > 0)
        {
            contribution.Reward.Release(contribution.RewardQuantity);
        }

        // видаляємо пов'язані транзакції та деталі доставки
        _context.Transactions.RemoveRange(contribution.Transactions);
        if (contribution.DeliveryDetails != null)
        {
            _context.DeliveryDetails.Remove(contribution.DeliveryDetails);
        }

        _context.Contributions.Remove(contribution);

        // зібрана сума перераховується без видаленого внеску (Consistency)
        project.RaisedAmount = project.Contributions
            .Where(c => c.Id != contribution.Id && c.Status == ContributionStatus.Paid)
            .Sum(c => c.Amount);

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Внесок успішно видалено.";
        return RedirectToAction(nameof(Contributions));
    }

    // ======================= ОНОВЛЕННЯ ПРОЄКТІВ =======================

    [HttpGet]
    public async Task<IActionResult> Updates()
    {
        var updates = await _context.ProjectUpdates
            .AsNoTracking()
            .Include(u => u.Project)
            .OrderByDescending(u => u.PublishedDate)
            .ToListAsync();

        return View(updates);
    }

    [HttpGet]
    public async Task<IActionResult> EditUpdate(int id)
    {
        var update = await _context.ProjectUpdates
            .Include(u => u.Project)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (update == null) return NotFound();

        return View("UpdateForm", new UpdateFormViewModel
        {
            Id = update.Id,
            ProjectId = update.ProjectId,
            ProjectTitle = update.Project?.Title ?? string.Empty,
            Title = update.Title,
            Content = update.Content,
            IsSponsorsOnly = update.IsSponsorsOnly
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUpdate(UpdateFormViewModel model)
    {
        var update = await _context.ProjectUpdates.FindAsync(model.Id);
        if (update == null) return NotFound();

        if (!ModelState.IsValid) return View("UpdateForm", model);

        update.Title = model.Title;
        update.Content = model.Content;
        update.IsSponsorsOnly = model.IsSponsorsOnly;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Оновлення проєкту успішно збережено.";
        return RedirectToAction(nameof(Updates));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUpdate(int id)
    {
        var update = await _context.ProjectUpdates.FindAsync(id);
        if (update == null) return NotFound();

        _context.ProjectUpdates.Remove(update);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Оновлення проєкту успішно видалено.";
        return RedirectToAction(nameof(Updates));
    }

    // ======================= ДОСТАВКА =======================

    [HttpGet]
    public async Task<IActionResult> Deliveries()
    {
        var deliveries = await _context.DeliveryDetails
            .AsNoTracking()
            .Include(d => d.Contribution)
                .ThenInclude(c => c.Project)
            .Include(d => d.Contribution)
                .ThenInclude(c => c.Sponsor)
            .OrderBy(d => d.Id)
            .ToListAsync();

        return View(deliveries);
    }

    [HttpGet]
    public async Task<IActionResult> EditDelivery(int id)
    {
        var delivery = await _context.DeliveryDetails
            .Include(d => d.Contribution)
                .ThenInclude(c => c.Project)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (delivery == null) return NotFound();

        return View("DeliveryForm", new DeliveryFormViewModel
        {
            Id = delivery.Id,
            ContributionId = delivery.ContributionId,
            ContributionTitle = delivery.Contribution?.Project?.Title ?? $"Внесок #{delivery.ContributionId}",
            RecipientFullName = delivery.RecipientFullName,
            Phone = delivery.Phone,
            City = delivery.City,
            AddressOrBranch = delivery.AddressOrBranch,
            TrackingNumber = delivery.TrackingNumber,
            Status = delivery.Status
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditDelivery(DeliveryFormViewModel model)
    {
        var delivery = await _context.DeliveryDetails.FindAsync(model.Id);
        if (delivery == null) return NotFound();

        if (!ModelState.IsValid) return View("DeliveryForm", model);

        delivery.RecipientFullName = model.RecipientFullName.Trim();
        delivery.Phone = model.Phone.Trim();
        delivery.City = model.City.Trim();
        delivery.AddressOrBranch = model.AddressOrBranch.Trim();
        delivery.TrackingNumber = string.IsNullOrWhiteSpace(model.TrackingNumber) ? null : model.TrackingNumber.Trim();

        // синхронізуємо статус та дати
        if (model.Status != delivery.Status)
        {
            switch (model.Status)
            {
                case DeliveryStatus.AwaitingShipment:
                    delivery.Status = DeliveryStatus.AwaitingShipment;
                    delivery.ShippedDate = null;
                    delivery.DeliveredDate = null;
                    break;
                case DeliveryStatus.Shipped:
                    delivery.Status = DeliveryStatus.Shipped;
                    delivery.ShippedDate ??= DateTime.UtcNow;
                    delivery.DeliveredDate = null;
                    break;
                case DeliveryStatus.Delivered:
                    delivery.Status = DeliveryStatus.Delivered;
                    delivery.ShippedDate ??= DateTime.UtcNow;
                    delivery.DeliveredDate ??= DateTime.UtcNow;
                    break;
            }
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Дані доставки успішно оновлено.";
        return RedirectToAction(nameof(Deliveries));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDelivery(int id)
    {
        var delivery = await _context.DeliveryDetails.FindAsync(id);
        if (delivery == null) return NotFound();

        _context.DeliveryDetails.Remove(delivery);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Дані доставки успішно видалено.";
        return RedirectToAction(nameof(Deliveries));
    }

    // ======================= КОРИСТУВАЧІ =======================

    [HttpGet]
    public async Task<IActionResult> Users()
    {
        var users = await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .ToListAsync();

        var rows = new List<AdminUserRowViewModel>();
        foreach (var user in users)
        {
            rows.Add(new AdminUserRowViewModel
            {
                User = user,
                Roles = await _userManager.GetRolesAsync(user),
                ProjectsCount = await _context.Projects.CountAsync(p => p.AuthorId == user.Id),
                ContributionsCount = await _context.Contributions.CountAsync(c => c.SponsorId == user.Id)
            });
        }

        return View(rows);
    }

    [HttpGet]
    public async Task<IActionResult> EditUser(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var roles = await _userManager.GetRolesAsync(user);

        return View("UserForm", new EditUserViewModel
        {
            UserId = user.Id,
            Email = user.Email ?? user.UserName ?? string.Empty,
            SelectedRole = roles.FirstOrDefault() ?? Roles.User,
            AvailableRoles = new[] { Roles.User, Roles.Moderator, Roles.Admin },
            IsBlocked = user.IsBlocked
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(EditUserViewModel model)
    {
        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user == null) return NotFound();

        if (!ModelState.IsValid)
        {
            model.AvailableRoles = new[] { Roles.User, Roles.Moderator, Roles.Admin };
            model.IsBlocked = user.IsBlocked;
            return View("UserForm", model);
        }

        var allowedRoles = new[] { Roles.User, Roles.Moderator, Roles.Admin };
        if (!allowedRoles.Contains(model.SelectedRole))
        {
            ModelState.AddModelError(nameof(model.SelectedRole), "Невідома роль.");
            model.AvailableRoles = allowedRoles;
            model.IsBlocked = user.IsBlocked;
            return View("UserForm", model);
        }

        // заборона зняти роль адміна з останнього адміністратора
        if (!string.Equals(model.SelectedRole, Roles.Admin, StringComparison.Ordinal)
            && await _userManager.IsInRoleAsync(user, Roles.Admin))
        {
            var admins = await _userManager.GetUsersInRoleAsync(Roles.Admin);
            if (admins.Count <= 1)
            {
                ModelState.AddModelError(string.Empty, "Неможливо змінити роль останнього адміністратора.");
                model.AvailableRoles = new[] { Roles.User, Roles.Moderator, Roles.Admin };
                model.IsBlocked = user.IsBlocked;
                return View("UserForm", model);
            }
        }

        // зміна ролі — єдина транзакція: скидання і призначення ролей
        // та ротація security stamp застосовуються атомарно
        await using var transaction = await _context.Database.BeginTransactionAsync();

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Any())
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
        }
        await _userManager.AddToRoleAsync(user, model.SelectedRole);

        // ротація security stamp, щоб нові ролі застосувалися одразу
        await _userManager.UpdateSecurityStampAsync(user);

        await transaction.CommitAsync();

        TempData["SuccessMessage"] = $"Роль користувача {model.Email} змінено на {model.SelectedRole}.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BlockUser(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser?.Id == user.Id)
        {
            TempData["ErrorMessage"] = "Неможливо заблокувати власний акаунт.";
            return RedirectToAction(nameof(Users));
        }

        if (await _userManager.IsInRoleAsync(user, Roles.Admin))
        {
            var admins = await _userManager.GetUsersInRoleAsync(Roles.Admin);
            if (admins.Count <= 1)
            {
                TempData["ErrorMessage"] = "Неможливо заблокувати останнього адміністратора.";
                return RedirectToAction(nameof(Users));
            }
        }

        user.Block();

        // блокування та інвалідація сесій — одна транзакція
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _userManager.UpdateAsync(user);
        // інвалідація активних сесій: stamp змінюється -> користувача розлогінить
        await _userManager.UpdateSecurityStampAsync(user);
        await transaction.CommitAsync();

        TempData["SuccessMessage"] = $"Користувача {user.Email} заблоковано.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnblockUser(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        user.Unblock();
        await _userManager.UpdateAsync(user);

        TempData["SuccessMessage"] = $"Користувача {user.Email} розблоковано.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser?.Id == user.Id)
        {
            TempData["ErrorMessage"] = "Неможливо видалити власний акаунт.";
            return RedirectToAction(nameof(Users));
        }

        if (await _userManager.IsInRoleAsync(user, Roles.Admin))
        {
            var admins = await _userManager.GetUsersInRoleAsync(Roles.Admin);
            if (admins.Count <= 1)
            {
                TempData["ErrorMessage"] = "Неможливо видалити останнього адміністратора.";
                return RedirectToAction(nameof(Users));
            }
        }

        if (await _context.Projects.AnyAsync(p => p.AuthorId == id))
        {
            TempData["ErrorMessage"] = "Неможливо видалити користувача, який має проєкти.";
            return RedirectToAction(nameof(Users));
        }

        if (await _context.Contributions.AnyAsync(c => c.SponsorId == id))
        {
            TempData["ErrorMessage"] = "Неможливо видалити користувача, який має внески.";
            return RedirectToAction(nameof(Users));
        }

        var email = user.Email;
        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = "Не вдалося видалити користувача: " +
                string.Join("; ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Users));
        }

        TempData["SuccessMessage"] = $"Користувача {email} успішно видалено.";
        return RedirectToAction(nameof(Users));
    }

    // ======================= ЖУРНАЛИ (ЛИШЕ ПЕРЕГЛЯД) =======================

    [HttpGet]
    public async Task<IActionResult> Transactions()
    {
        var transactions = await _context.Transactions
            .AsNoTracking()
            .Include(t => t.Project)
            .Include(t => t.Contribution)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        return View(transactions);
    }

    [HttpGet]
    public async Task<IActionResult> Moderation()
    {
        var decisions = await _context.ModerationDecisions
            .AsNoTracking()
            .Include(m => m.Project)
            .Include(m => m.Moderator)
            .OrderByDescending(m => m.DecisionDate)
            .ToListAsync();

        return View(decisions);
    }
}
