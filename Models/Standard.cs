using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SecurityNorms.Models;

public class Standard
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Version { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    public DateTime ImportedAt { get; set; } = DateTime.UtcNow;

    public string? ImportedByUserId { get; set; }

    [ForeignKey(nameof(ImportedByUserId))]
    public ApplicationUser? ImportedBy { get; set; }

    public ICollection<Category> Categories { get; set; } = new List<Category>();
    public ICollection<AuditSession> AuditSessions { get; set; } = new List<AuditSession>();
}
