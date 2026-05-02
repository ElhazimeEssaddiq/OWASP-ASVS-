using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SecurityNorms.Models;
using SecurityNorms.Services;

namespace SecurityNorms.Controllers;

[Authorize]
public class ReportController : Controller
{
    private readonly AuditService _auditService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReportController(AuditService auditService, UserManager<ApplicationUser> userManager)
    {
        _auditService = auditService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        bool isAdmin = User.IsInRole("Admin");
        var vm = await _auditService.GetReportAsync(id, user.Id, isAdmin);
        if (vm == null) return NotFound();
        return View(vm);
    }
}
