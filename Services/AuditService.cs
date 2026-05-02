using Microsoft.EntityFrameworkCore;
using SecurityNorms.Data;
using SecurityNorms.Models;
using SecurityNorms.Models.ViewModels;

namespace SecurityNorms.Services;

public class AuditService
{
    private readonly ApplicationDbContext _db;

    public AuditService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<AuditSession> CreateAuditSessionAsync(string userId, int standardId, string projectName, string? description, int targetLevel)
    {
        var session = new AuditSession
        {
            UserId = userId,
            StandardId = standardId,
            ProjectName = projectName,
            ProjectDescription = description,
            TargetLevel = targetLevel,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Status = AuditSessionStatus.InProgress
        };
        _db.AuditSessions.Add(session);
        await _db.SaveChangesAsync();

        var items = await GetApplicableItemsAsync(standardId, targetLevel);
        foreach (var item in items)
        {
            _db.AuditResults.Add(new AuditResult
            {
                AuditSessionId = session.Id,
                VerificationItemId = item.Id,
                Status = AuditResultStatus.Unknown,
                UpdatedAt = DateTime.UtcNow
            });
        }
        await _db.SaveChangesAsync();
        return session;
    }

    private async Task<List<VerificationItem>> GetApplicableItemsAsync(int standardId, int targetLevel)
    {
        var query = _db.VerificationItems
            .Include(v => v.SubCategory).ThenInclude(s => s.Category)
            .Where(v => v.SubCategory.Category.StandardId == standardId);

        query = targetLevel switch
        {
            1 => query.Where(v => v.Level1),
            2 => query.Where(v => v.Level2),
            3 => query.Where(v => v.Level3),
            _ => query
        };

        return await query.OrderBy(v => v.SubCategory.Category.SortOrder)
            .ThenBy(v => v.SubCategory.SortOrder)
            .ThenBy(v => v.SortOrder)
            .ToListAsync();
    }

    public async Task<AuditChecklistViewModel?> GetChecklistAsync(int sessionId, string userId, bool isAdmin = false)
    {
        var session = await _db.AuditSessions
            .Include(s => s.Standard)
            .FirstOrDefaultAsync(s => s.Id == sessionId && (s.UserId == userId || isAdmin));

        if (session == null) return null;

        var results = await _db.AuditResults
            .Include(r => r.VerificationItem).ThenInclude(v => v.SubCategory).ThenInclude(s => s.Category)
            .Where(r => r.AuditSessionId == sessionId)
            .OrderBy(r => r.VerificationItem.SubCategory.Category.SortOrder)
            .ThenBy(r => r.VerificationItem.SubCategory.SortOrder)
            .ThenBy(r => r.VerificationItem.SortOrder)
            .ToListAsync();

        var categories = results
            .GroupBy(r => r.VerificationItem.SubCategory.Category)
            .Select(cg => new CategoryChecklistGroup
            {
                CategoryId = cg.Key.Id,
                CategoryCode = cg.Key.CategoryCode,
                CategoryName = cg.Key.Name,
                SubCategories = cg.GroupBy(r => r.VerificationItem.SubCategory)
                    .Select(sg => new SubCategoryChecklistGroup
                    {
                        SubCategoryId = sg.Key.Id,
                        SubCategoryCode = sg.Key.SubCategoryCode,
                        SubCategoryName = sg.Key.Name,
                        Items = sg.Select(r => new AuditResultItemViewModel
                        {
                            AuditResultId = r.Id,
                            VerificationItemId = r.VerificationItemId,
                            ItemCode = r.VerificationItem.ItemCode,
                            Description = r.VerificationItem.Description,
                            CWE = r.VerificationItem.CWE,
                            Status = r.Status,
                            Notes = r.Notes
                        }).ToList()
                    }).ToList()
            }).ToList();

        var total = results.Count;
        var answered = results.Count(r => r.Status != AuditResultStatus.Unknown);

        return new AuditChecklistViewModel
        {
            AuditSessionId = sessionId,
            ProjectName = session.ProjectName,
            StandardName = session.Standard.Name,
            TargetLevel = session.TargetLevel,
            Status = session.Status,
            TotalItems = total,
            AnsweredItems = answered,
            Categories = categories
        };
    }

    public async Task<bool> UpdateAuditResultAsync(int resultId, AuditResultStatus status, string? notes, string userId)
    {
        var result = await _db.AuditResults
            .Include(r => r.AuditSession)
            .FirstOrDefaultAsync(r => r.Id == resultId && r.AuditSession.UserId == userId);

        if (result == null) return false;

        result.Status = status;
        result.Notes = notes;
        result.UpdatedAt = DateTime.UtcNow;
        result.AuditSession.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<AuditSessionSummary>> GetUserAuditsAsync(string userId)
    {
        var sessions = await _db.AuditSessions
            .Include(s => s.Standard)
            .Include(s => s.AuditResults)
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.UpdatedAt)
            .ToListAsync();

        return sessions.Select(s => new AuditSessionSummary
        {
            Id = s.Id,
            ProjectName = s.ProjectName,
            StandardName = s.Standard.Name,
            TargetLevel = s.TargetLevel,
            Status = s.Status,
            UpdatedAt = s.UpdatedAt,
            TotalItems = s.AuditResults.Count,
            AnsweredItems = s.AuditResults.Count(r => r.Status != AuditResultStatus.Unknown)
        }).ToList();
    }

    public async Task<bool> CompleteAuditAsync(int sessionId, string userId)
    {
        var session = await _db.AuditSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId);
        if (session == null) return false;
        session.Status = AuditSessionStatus.Completed;
        session.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAuditAsync(int sessionId, string userId, bool isAdmin = false)
    {
        var session = await _db.AuditSessions.FirstOrDefaultAsync(s => s.Id == sessionId && (s.UserId == userId || isAdmin));
        if (session == null) return false;
        _db.AuditSessions.Remove(session);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<ReportViewModel?> GetReportAsync(int sessionId, string userId, bool isAdmin = false)
    {
        var session = await _db.AuditSessions
            .Include(s => s.Standard)
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == sessionId && (s.UserId == userId || isAdmin));

        if (session == null) return null;

        var results = await _db.AuditResults
            .Include(r => r.VerificationItem).ThenInclude(v => v.SubCategory).ThenInclude(s => s.Category)
            .Where(r => r.AuditSessionId == sessionId)
            .OrderBy(r => r.VerificationItem.SubCategory.Category.SortOrder)
            .ThenBy(r => r.VerificationItem.SubCategory.SortOrder)
            .ThenBy(r => r.VerificationItem.SortOrder)
            .ToListAsync();

        var categories = results
            .GroupBy(r => r.VerificationItem.SubCategory.Category)
            .Select(cg => new CategoryReportGroup
            {
                CategoryCode = cg.Key.CategoryCode,
                CategoryName = cg.Key.Name,
                TotalItems = cg.Count(),
                ValidCount = cg.Count(r => r.Status == AuditResultStatus.Valid),
                NotValidCount = cg.Count(r => r.Status == AuditResultStatus.NotValid),
                NotApplicableCount = cg.Count(r => r.Status == AuditResultStatus.NotApplicable),
                UnknownCount = cg.Count(r => r.Status == AuditResultStatus.Unknown),
                SubCategories = cg.GroupBy(r => r.VerificationItem.SubCategory)
                    .Select(sg => new SubCategoryReportGroup
                    {
                        SubCategoryCode = sg.Key.SubCategoryCode,
                        SubCategoryName = sg.Key.Name,
                        Items = sg.Select(r => new ReportItemViewModel
                        {
                            ItemCode = r.VerificationItem.ItemCode,
                            Description = r.VerificationItem.Description,
                            CWE = r.VerificationItem.CWE,
                            Status = r.Status,
                            Notes = r.Notes
                        }).ToList()
                    }).ToList()
            }).ToList();

        return new ReportViewModel
        {
            AuditSessionId = sessionId,
            ProjectName = session.ProjectName,
            ProjectDescription = session.ProjectDescription,
            StandardName = session.Standard.Name,
            AuditorName = session.User.FullName,
            TargetLevel = session.TargetLevel,
            CreatedAt = session.CreatedAt,
            Status = session.Status,
            TotalItems = results.Count,
            ValidCount = results.Count(r => r.Status == AuditResultStatus.Valid),
            NotValidCount = results.Count(r => r.Status == AuditResultStatus.NotValid),
            NotApplicableCount = results.Count(r => r.Status == AuditResultStatus.NotApplicable),
            UnknownCount = results.Count(r => r.Status == AuditResultStatus.Unknown),
            Categories = categories
        };
    }
}
