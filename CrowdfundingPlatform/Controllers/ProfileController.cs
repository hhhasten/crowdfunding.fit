using CrowdfundingPlatform.Data;
using CrowdfundingPlatform.Models.Entities;
using CrowdfundingPlatform.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CrowdfundingPlatform.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfileController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return NotFound();

        // мої проєкти
        var myProjects = await _context.Projects
            .Include(p => p.Category)
            .Where(p => p.AuthorId == user.Id)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        // мої внески
        var myContributions = await _context.Contributions
            .Include(c => c.Project)
            .Include(c => c.Reward)
            .Include(c => c.DeliveryDetails)
            .Where(c => c.SponsorId == user.Id)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var model = new ProfileViewModel
        {
            User = user,
            MyProjects = myProjects,
            MyContributions = myContributions
        };

        return View(model);
    }
}