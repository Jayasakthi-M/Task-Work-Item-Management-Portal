using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskPortal.Api.Models;

/// <summary>
/// Represents a task or work item tracked in the portal.
/// </summary>
[Table("Tasks", Schema = "dbo")]
public class WorkTask
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int TaskId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Required]
    [MaxLength(20)]
    public string Priority { get; set; } = "Medium";

    public DateTime? DueDate { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal? EstimatedHours { get; set; }

    [MaxLength(120)]
    public string? Assignee { get; set; }

    [Required]
    public int CategoryId { get; set; }

    [ForeignKey(nameof(CategoryId))]
    public Category? Category { get; set; }

    [Required]
    public int StatusId { get; set; }

    [ForeignKey(nameof(StatusId))]
    public WorkStatus? Status { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
