using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SecurityNorms.Models;

public class Category
{
    public int Id { get; set; }

    public int StandardId { get; set; }

    [ForeignKey(nameof(StandardId))]
    public Standard Standard { get; set; } = null!;

    [Required, MaxLength(20)]
    public string CategoryCode { get; set; } = string.Empty;

    [Required, MaxLength(300)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    public int SortOrder { get; set; }

    public ICollection<SubCategory> SubCategories { get; set; } = new List<SubCategory>();
}
