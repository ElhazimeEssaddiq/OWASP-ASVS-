namespace SecurityNorms.Models.ViewModels;

public class ReportViewModel
{
    public int AuditSessionId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string? ProjectDescription { get; set; }
    public string StandardName { get; set; } = string.Empty;
    public string AuditorName { get; set; } = string.Empty;
    public int TargetLevel { get; set; }
    public DateTime CreatedAt { get; set; }
    public AuditSessionStatus Status { get; set; }

    public int TotalItems { get; set; }
    public int ValidCount { get; set; }
    public int NotValidCount { get; set; }
    public int NotApplicableCount { get; set; }
    public int UnknownCount { get; set; }

    public double CompliancePercent =>
        (TotalItems - UnknownCount - NotApplicableCount) > 0
            ? Math.Round((double)ValidCount / (TotalItems - UnknownCount - NotApplicableCount) * 100, 1)
            : 0;

    public List<CategoryReportGroup> Categories { get; set; } = new();
}

public class CategoryReportGroup
{
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int TotalItems { get; set; }
    public int ValidCount { get; set; }
    public int NotValidCount { get; set; }
    public int NotApplicableCount { get; set; }
    public int UnknownCount { get; set; }
    public double CompliancePercent =>
        (TotalItems - UnknownCount - NotApplicableCount) > 0
            ? Math.Round((double)ValidCount / (TotalItems - UnknownCount - NotApplicableCount) * 100, 1)
            : 0;
    public List<SubCategoryReportGroup> SubCategories { get; set; } = new();
}

public class SubCategoryReportGroup
{
    public string SubCategoryCode { get; set; } = string.Empty;
    public string SubCategoryName { get; set; } = string.Empty;
    public List<ReportItemViewModel> Items { get; set; } = new();
}

public class ReportItemViewModel
{
    public string ItemCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? CWE { get; set; }
    public AuditResultStatus Status { get; set; }
    public string? Notes { get; set; }
}
