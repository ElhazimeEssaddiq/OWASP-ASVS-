using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace SecurityNorms.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Organization { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<AuditSession> AuditSessions { get; set; } = new List<AuditSession>();
    public ICollection<Standard> ImportedStandards { get; set; } = new List<Standard>();
}
