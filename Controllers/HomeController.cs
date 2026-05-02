using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SecurityNorms.Models;
using SecurityNorms.Models.ViewModels;
using SecurityNorms.Services;

namespace SecurityNorms.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AuditService _auditService;

    public HomeController(UserManager<ApplicationUser> userManager, AuditService auditService)
    {
        _userManager = userManager;
        _auditService = auditService;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var allAudits = await _auditService.GetUserAuditsAsync(user.Id);

        var vm = new DashboardViewModel
        {
            UserName = user.FullName,
            TotalAudits = allAudits.Count,
            InProgressAudits = allAudits.Count(a => a.Status == AuditSessionStatus.InProgress),
            CompletedAudits = allAudits.Count(a => a.Status == AuditSessionStatus.Completed),
            RecentAudits = allAudits.Take(5).ToList()
        };
        return View(vm);
    }
}
