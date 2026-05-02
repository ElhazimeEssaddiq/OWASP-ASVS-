using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SecurityNorms.Data;
using SecurityNorms.Models;
using SecurityNorms.Models.ViewModels;
using SecurityNorms.Services;

namespace SecurityNorms.Controllers;

[Authorize]
public class AuditController : Controller
{
    private readonly AuditService _auditService;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AuditController(AuditService auditService, ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _auditService = auditService;
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        var audits = await _auditService.GetUserAuditsAsync(user.Id);
        return View(new MyAuditsViewModel { Audits = audits });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var standards = await _db.Standards.OrderBy(s => s.Name).ToListAsync();
        if (!standards.Any())
        {
            TempData["Warning"] = "No standards available. Please ask an Admin to import a standard first.";
            return RedirectToAction(nameof(Index));
        }

        var vm = new AuditCreateViewModel
        {
            Standards = standards.Select(s => new SelectListItem(s.Name + " " + s.Version, s.Id.ToString())).ToList()
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AuditCreateViewModel model)
    {
        var standards = await _db.Standards.OrderBy(s => s.Name).ToListAsync();
        model.Standards = standards.Select(s => new SelectListItem(s.Name + " " + s.Version, s.Id.ToString())).ToList();

        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var session = await _auditService.CreateAuditSessionAsync(user.Id, model.StandardId, model.ProjectName, model.ProjectDescription, model.TargetLevel);
        return RedirectToAction(nameof(Checklist), new { id = session.Id });
    }

    public async Task<IActionResult> Checklist(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        bool isAdmin = User.IsInRole("Admin");
        var vm = await _auditService.GetChecklistAsync(id, user.Id, isAdmin);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        await _auditService.CompleteAuditAsync(id, user.Id);
        TempData["Success"] = "Audit marked as completed.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        bool isAdmin = User.IsInRole("Admin");
        await _auditService.DeleteAuditAsync(id, user.Id, isAdmin);
        TempData["Success"] = "Audit deleted.";
        return RedirectToAction(nameof(Index));
    }
}
