using System.ComponentModel.DataAnnotations;

namespace SecurityNorms.Models.ViewModels;

public class AdminUserViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? Organization { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminStandardViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ImportedAt { get; set; }
    public string ImportedBy { get; set; } = string.Empty;
    public int CategoryCount { get; set; }
    public int SubCategoryCount { get; set; }
    public int ItemCount { get; set; }
}

public class ImportStandardViewModel
{
    [Required, MaxLength(200)]
    [Display(Name = "Standard Name")]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Version { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Required]
    [Display(Name = "ASVS File (XML or XLSX)")]
    public IFormFile XmlFile { get; set; } = null!;
}

public class AdminAllAuditsViewModel
{
    public List<AdminAuditRowViewModel> Audits { get; set; } = new();
}

public class AdminAuditRowViewModel
{
    public int Id { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string StandardName { get; set; } = string.Empty;
    public int TargetLevel { get; set; }
    public AuditSessionStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
