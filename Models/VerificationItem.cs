using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SecurityNorms.Models;

public class VerificationItem
{
    public int Id { get; set; }

    public int SubCategoryId { get; set; }

    [ForeignKey(nameof(SubCategoryId))]
    public SubCategory SubCategory { get; set; } = null!;

    [Required, MaxLength(30)]
    public string ItemCode { get; set; } = string.Empty;

    [Required, MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    public bool Level1 { get; set; }
    public bool Level2 { get; set; }
    public bool Level3 { get; set; }

    [MaxLength(50)]
    public string? CWE { get; set; }

    public int SortOrder { get; set; }

    public ICollection<AuditResult> AuditResults { get; set; } = new List<AuditResult>();
}
