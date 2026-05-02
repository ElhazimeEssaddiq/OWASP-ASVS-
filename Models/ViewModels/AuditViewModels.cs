using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SecurityNorms.Models.ViewModels;

public class AuditCreateViewModel
{
    [Required, MaxLength(300)]
    [Display(Name = "Project Name")]
    public string ProjectName { get; set; } = string.Empty;

    [MaxLength(2000)]
    [Display(Name = "Project Description")]
    public string? ProjectDescription { get; set; }

    [Required]
    [Display(Name = "Standard")]
    public int StandardId { get; set; }

    [Required, Range(1, 3)]
    [Display(Name = "Target Verification Level")]
    public int TargetLevel { get; set; } = 1;

    public List<SelectListItem> Standards { get; set; } = new();
}

public class AuditChecklistViewModel
{
    public int AuditSessionId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string StandardName { get; set; } = string.Empty;
    public int TargetLevel { get; set; }
    public AuditSessionStatus Status { get; set; }

    public int TotalItems { get; set; }
    public int AnsweredItems { get; set; }
    public double CompletionPercent => TotalItems > 0 ? Math.Round((double)AnsweredItems / TotalItems * 100, 1) : 0;

    public List<CategoryChecklistGroup> Categories { get; set; } = new();
}

public class CategoryChecklistGroup
{
    public int CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public List<SubCategoryChecklistGroup> SubCategories { get; set; } = new();
}

public class SubCategoryChecklistGroup
{
    public int SubCategoryId { get; set; }
    public string SubCategoryCode { get; set; } = string.Empty;
    public string SubCategoryName { get; set; } = string.Empty;
    public List<AuditResultItemViewModel> Items { get; set; } = new();
}

public class AuditResultItemViewModel
{
    public int AuditResultId { get; set; }
    public int VerificationItemId { get; set; }
    public string ItemCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? CWE { get; set; }
    public AuditResultStatus Status { get; set; }
    public string? Notes { get; set; }
}

public class MyAuditsViewModel
{
    public List<AuditSessionSummary> Audits { get; set; } = new();
}
