using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SecurityNorms.Models;

public class AuditResult
{
    public int Id { get; set; }

    public int AuditSessionId { get; set; }

    [ForeignKey(nameof(AuditSessionId))]
    public AuditSession AuditSession { get; set; } = null!;

    public int VerificationItemId { get; set; }

    [ForeignKey(nameof(VerificationItemId))]
    public VerificationItem VerificationItem { get; set; } = null!;

    public AuditResultStatus Status { get; set; } = AuditResultStatus.Unknown;

    [MaxLength(4000)]
    public string? Notes { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
