namespace SecurityNorms.Models.ViewModels;

public class DashboardViewModel
{
    public string UserName { get; set; } = string.Empty;
    public int TotalAudits { get; set; }
    public int InProgressAudits { get; set; }
    public int CompletedAudits { get; set; }
    public List<AuditSessionSummary> RecentAudits { get; set; } = new();
}

public class AuditSessionSummary
{
    public int Id { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string StandardName { get; set; } = string.Empty;
    public int TargetLevel { get; set; }
    public AuditSessionStatus Status { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int TotalItems { get; set; }
    public int AnsweredItems { get; set; }
    public double CompletionPercent => TotalItems > 0 ? Math.Round((double)AnsweredItems / TotalItems * 100, 1) : 0;
}
