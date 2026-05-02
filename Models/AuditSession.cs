using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SecurityNorms.Models;

public class AuditSession
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    public ApplicationUser User { get; set; } = null!;

    public int StandardId { get; set; }

    [ForeignKey(nameof(StandardId))]
    public Standard Standard { get; set; } = null!;

    [Required, MaxLength(300)]
    public string ProjectName { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? ProjectDescription { get; set; }

    public int TargetLevel { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public AuditSessionStatus Status { get; set; } = AuditSessionStatus.InProgress;

    public ICollection<AuditResult> AuditResults { get; set; } = new List<AuditResult>();
}
