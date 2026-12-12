using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskPortal.Api.Models;

/// <summary>
/// Represents a task category used to classify work items.
/// </summary>
[Table("Categories", Schema = "dbo")]
public class Category
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int CategoryId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required]
    [MaxLength(7)]
    public string ColorHex { get; set; } = "#4F46E5";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<WorkTask> Tasks { get; set; } = new List<WorkTask>();
}
