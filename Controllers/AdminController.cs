using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecurityNorms.Data;
using SecurityNorms.Models;
using SecurityNorms.Models.ViewModels;
using SecurityNorms.Services;

namespace SecurityNorms.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly XmlImportService _xmlImport;
    private readonly ExcelImportService _excelImport;

    public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, XmlImportService xmlImport, ExcelImportService excelImport)
    {
        _db = db;
        _userManager = userManager;
        _xmlImport = xmlImport;
        _excelImport = excelImport;
    }

    // Standards
    public async Task<IActionResult> Standards()
    {
        var standards = await _db.Standards
            .Include(s => s.ImportedBy)
            .Include(s => s.Categories).ThenInclude(c => c.SubCategories).ThenInclude(sc => sc.VerificationItems)
            .OrderByDescending(s => s.ImportedAt)
            .ToListAsync();

        var vm = standards.Select(s => new AdminStandardViewModel
        {
            Id = s.Id,
            Name = s.Name,
            Version = s.Version,
            Description = s.Description,
            ImportedAt = s.ImportedAt,
            ImportedBy = s.ImportedBy?.FullName ?? "System",
            CategoryCount = s.Categories.Count,
            SubCategoryCount = s.Categories.Sum(c => c.SubCategories.Count),
            ItemCount = s.Categories.Sum(c => c.SubCategories.Sum(sc => sc.VerificationItems.Count))
        }).ToList();

        return View(vm);
    }

    [HttpGet]
    public IActionResult ImportStandard() => View(new ImportStandardViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportStandard(ImportStandardViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        using var stream = model.XmlFile.OpenReadStream();
        var ext = Path.GetExtension(model.XmlFile.FileName).ToLowerInvariant();
        XmlImportResult result;
        if (ext is ".xlsx" or ".xls")
            result = await _excelImport.ImportAsync(stream, model.Name, model.Version, model.Description, user.Id);
        else
            result = await _xmlImport.ImportAsync(stream, model.Name, model.Version, model.Description, user.Id);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, $"Import failed: {result.ErrorMessage}");
            return View(model);
        }

        TempData["Success"] = $"Standard imported successfully: {result.CategoriesImported} categories, {result.SubCategoriesImported} subcategories, {result.ItemsImported} items.";
        return RedirectToAction(nameof(Standards));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStandard(int id)
    {
        var standard = await _db.Standards.FindAsync(id);
        if (standard == null) return NotFound();
        _db.Standards.Remove(standard);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Standard deleted.";
        return RedirectToAction(nameof(Standards));
    }

    // Users
    public async Task<IActionResult> Users()
    {
        var users = await _userManager.Users.OrderBy(u => u.FullName).ToListAsync();
        var vmList = new List<AdminUserViewModel>();
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            vmList.Add(new AdminUserViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? "",
                Role = roles.FirstOrDefault() ?? "None",
                Organization = u.Organization,
                CreatedAt = u.CreatedAt
            });
        }
        return View(vmList);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(string userId, string newRole)
    {
        if (newRole != "Admin" && newRole != "Auditor")
            return BadRequest();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser?.Id == userId)
        {
            TempData["Error"] = "You cannot change your own role.";
            return RedirectToAction(nameof(Users));
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, newRole);

        TempData["Success"] = $"Role updated for {user.FullName}.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(string userId)
    {
        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser?.Id == userId)
        {
            TempData["Error"] = "You cannot delete your own account.";
            return RedirectToAction(nameof(Users));
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();

        await _userManager.DeleteAsync(user);
        TempData["Success"] = "User deleted.";
        return RedirectToAction(nameof(Users));
    }

    // All Audits
    public async Task<IActionResult> AllAudits(string? userId = null, int? standardId = null, string? status = null)
    {
        var query = _db.AuditSessions
            .Include(s => s.User)
            .Include(s => s.Standard)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(userId))
            query = query.Where(s => s.UserId == userId);

        if (standardId.HasValue)
            query = query.Where(s => s.StandardId == standardId);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<AuditSessionStatus>(status, out var statusEnum))
            query = query.Where(s => s.Status == statusEnum);

        var sessions = await query.OrderByDescending(s => s.UpdatedAt).ToListAsync();

        var vm = new AdminAllAuditsViewModel
        {
            Audits = sessions.Select(s => new AdminAuditRowViewModel
            {
                Id = s.Id,
                ProjectName = s.ProjectName,
                UserName = s.User.FullName,
                StandardName = s.Standard.Name,
                TargetLevel = s.TargetLevel,
                Status = s.Status,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt
            }).ToList()
        };

        ViewBag.Users = await _userManager.Users.OrderBy(u => u.FullName).ToListAsync();
        ViewBag.Standards = await _db.Standards.OrderBy(s => s.Name).ToListAsync();
        ViewBag.SelectedUser = userId;
        ViewBag.SelectedStandard = standardId;
        ViewBag.SelectedStatus = status;

        return View(vm);
    }
}
