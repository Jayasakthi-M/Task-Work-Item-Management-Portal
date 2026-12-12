using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskPortal.Api.Models;

/// <summary>
/// Represents a workflow status for tasks (e.g., Backlog, In Progress, Done).
/// </summary>
[Table("Statuses", Schema = "dbo")]
public class WorkStatus
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int StatusId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? Description { get; set; }

    public int DisplayOrder { get; set; }

    [Required]
    [MaxLength(7)]
    public string ColorHex { get; set; } = "#64748B";

    public bool IsCompletedState { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<WorkTask> Tasks { get; set; } = new List<WorkTask>();
}
