using CrowdfundingPlatform.Data;
using CrowdfundingPlatform.Models.Entities;
using CrowdfundingPlatform.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CrowdfundingPlatform.Controllers;

[Authorize(Roles = "Admin,Moderator")]
public class ModerationController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ModerationController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // черга проєктів на модерацію
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var pendingProjects = await _context.Projects
            .Include(p => p.Category)
            .Include(p => p.Author)
            .Where(p => p.Status == ProjectStatus.UnderModeration)
            .OrderBy(p => p.CreatedAt)
            .ToListAsync();

        return View(pendingProjects);
    }

    // детальний перегляд проєкту модератором
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var project = await _context.Projects
            .Include(p => p.Category)
            .Include(p => p.Author)
            .Include(p => p.Rewards)
            .Include(p => p.Updates.OrderByDescending(u => u.PublishedDate))
            .Include(p => p.ModerationHistory.OrderByDescending(m => m.DecisionDate))
                .ThenInclude(m => m.Moderator)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null) return NotFound();

        return View(project);
    }

    // прийняття рішення (схвалення / на доопрацювання / відхилення)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int projectId, ModerationVerdict verdict, string? comment)
    {
        var project = await _context.Projects.FindAsync(projectId);
        if (project == null) return NotFound();

        var moderator = await _userManager.GetUserAsync(User);
        if (moderator == null) return Unauthorized();

        // рішення тільки для проєктів на модерації
        if (project.Status != ProjectStatus.UnderModeration)
        {
            TempData["ErrorMessage"] = "Рішення можна приймати лише для проєктів зі статусом «На модерації».";
            return RedirectToAction(nameof(Index));
        }

        // заборона модератору перевіряти свій проєкт
        if (project.AuthorId == moderator.Id)
        {
            TempData["ErrorMessage"] = "Модератор не може приймати рішення щодо власного проєкту.";
            return RedirectToAction(nameof(Index));
        }

        // обов'язковий коментар для відхилення або доопрацювання
        if (verdict != ModerationVerdict.Approved && string.IsNullOrWhiteSpace(comment))
        {
            TempData["ErrorMessage"] = "Для відхилення або відправки на доопрацювання необхідно вказати коментар.";
            return RedirectToAction(nameof(Details), new { id = projectId });
        }

        // зміна статусу
        project.ApplyModerationDecision(verdict);

        // якщо схвалено, одразу активуємо
        if (verdict == ModerationVerdict.Approved)
        {
            project.LaunchProject();
        }

        // історія модерації
        var decision = new ModerationDecision
        {
            ProjectId = project.Id,
            ModeratorId = moderator.Id,
            Verdict = verdict,
            Comment = string.IsNullOrWhiteSpace(comment) ? "Проєкт успішно пройшов перевірку." : comment,
            DecisionDate = DateTime.UtcNow
        };

        _context.ModerationDecisions.Add(decision);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = verdict switch
        {
            ModerationVerdict.Approved => $"Проєкт \"{project.Title}\" схвалено та опубліковано!",
            ModerationVerdict.NeedsRevision => $"Проєкт \"{project.Title}\" відправлено на доопрацювання.",
            ModerationVerdict.Rejected => $"Проєкт \"{project.Title}\" заблоковано.",
            _ => "Рішення збережено."
        };

        return RedirectToAction(nameof(Index));
    }
}