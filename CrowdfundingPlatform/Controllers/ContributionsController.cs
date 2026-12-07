using CrowdfundingPlatform.Data;
using CrowdfundingPlatform.Models.Entities;
using CrowdfundingPlatform.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CrowdfundingPlatform.Controllers;

[Authorize]
public class ContributionsController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ContributionsController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // форма підтримки проєкту
    [HttpGet]
    public async Task<IActionResult> Create(int projectId, int? rewardId)
    {
        var project = await _context.Projects
            .Include(p => p.Rewards)
            .FirstOrDefaultAsync(p => p.Id == projectId);

        if (project == null || project.Status != ProjectStatus.Active)
            return NotFound();

        ViewBag.SelectedRewardId = rewardId;
        return View(project);
    }

    // обробка внеску та створення транзакції
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int projectId, int? rewardId, decimal amount, 
        string? recipientFullName, string? phone, string? city, string? addressOrBranch)
    {
        var project = await _context.Projects
            .Include(p => p.Rewards)
            .Include(p => p.Contributions)
            .FirstOrDefaultAsync(p => p.Id == projectId);

        if (project == null || project.Status != ProjectStatus.Active)
            return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null) return Unauthorized();

        // заборона автору підтримувати власний проєкт
        if (project.AuthorId == currentUser.Id)
        {
            TempData["ErrorMessage"] = "Автор не може підтримувати власний проєкт.";
            return RedirectToAction("Details", "Projects", new { id = projectId });
        }

        Reward? selectedReward = null;
        if (rewardId.HasValue)
        {
            selectedReward = project.Rewards.FirstOrDefault(r => r.Id == rewardId.Value);
            if (selectedReward != null && amount < selectedReward.MinAmount)
            {
                ModelState.AddModelError("", $"Мінімальна сума для цієї винагороди: {selectedReward.MinAmount} {project.Currency}");
                ViewBag.SelectedRewardId = rewardId;
                return View(project);
            }
        }

        if (amount <= 0)
        {
            ModelState.AddModelError("", "Сума внеску повинна бути більшою за 0.");
            ViewBag.SelectedRewardId = rewardId;
            return View(project);
        }

        // резервування винагороди з лімітом кількості
        if (selectedReward != null && selectedReward.QuantityLimit.HasValue)
        {
            if (!selectedReward.Reserve(1))
            {
                ModelState.AddModelError("", "На жаль, ця винагорода вже недоступна (вичерпано ліміт кількості).");
                ViewBag.SelectedRewardId = rewardId;
                return View(project);
            }
        }

        // валідація даних для доставки
        if (selectedReward != null && selectedReward.RequiresDelivery)
        {
            if (string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(addressOrBranch) || 
                string.IsNullOrWhiteSpace(recipientFullName) || string.IsNullOrWhiteSpace(phone))
            {
                // якщо валідація не пройшла, знімаємо резерв
                if (selectedReward.QuantityLimit.HasValue)
                {
                    selectedReward.Release(1);
                }

                ModelState.AddModelError("", "Для обраної винагороди необхідно повністю заповнити дані доставки (ПІБ, телефон, місто та адресу).");
                ViewBag.SelectedRewardId = rewardId;
                return View(project);
            }
        }

        // збереження внеску
        var contribution = new Contribution
        {
            Project = project,
            ProjectId = projectId,
            SponsorId = currentUser.Id,
            RewardId = selectedReward?.Id,
            RewardQuantity = selectedReward != null ? 1 : 0,
            Amount = amount,
            Currency = project.Currency,
            Status = ContributionStatus.Paid,
            CreatedAt = DateTime.UtcNow
        };

        _context.Contributions.Add(contribution);

        // фіксація фінансової транзакції
        var transaction = new Transaction
        {
            Contribution = contribution,
            Amount = amount,
            Currency = project.Currency,
            Type = TransactionType.Payment,
            Status = TransactionStatus.Succeeded,
            ExternalPaymentId = $"TX-{Guid.NewGuid().ToString("N")[..8].ToUpper()}",
            CreatedAt = DateTime.UtcNow
        };

        _context.Transactions.Add(transaction);

        // оновлення зібраної суми: сума всіх оплачених внесків (Consistency)
        project.RaisedAmount = project.Contributions
            .Where(c => c.Status == ContributionStatus.Paid)
            .Sum(c => c.Amount);

        // створення запису доставки якщо винагорода потребує
        if (selectedReward != null && selectedReward.RequiresDelivery)
        {
            var delivery = new DeliveryDetails
            {
                Contribution = contribution,
                RecipientFullName = recipientFullName!,
                Phone = phone!,
                City = city!,
                AddressOrBranch = addressOrBranch!,
                Status = DeliveryStatus.AwaitingShipment
            };
            _context.DeliveryDetails.Add(delivery);
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Дякуємо! Ваш внесок у розмірі {amount} {project.Currency} успішно зараховано.";
        return RedirectToAction("Details", "Projects", new { id = projectId });
    }

    // підтвердження отримання спонсором
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmReceipt(int contributionId)
    {
        var contribution = await _context.Contributions
            .Include(c => c.DeliveryDetails)
            .FirstOrDefaultAsync(c => c.Id == contributionId);

        if (contribution == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null || contribution.SponsorId != currentUser.Id)
            return Forbid();

        if (contribution.DeliveryDetails == null || contribution.DeliveryDetails.Status != DeliveryStatus.Shipped)
        {
            TempData["ErrorMessage"] = "Підтвердити отримання можна лише для винагороди зі статусом «Відправлено».";
            return RedirectToAction("Index", "Profile");
        }

        contribution.DeliveryDetails.ConfirmReceipt();
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Дякуємо! Отримання винагороди успішно підтверджено.";
        return RedirectToAction("Index", "Profile");
    }
}