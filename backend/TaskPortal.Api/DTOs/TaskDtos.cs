using System.ComponentModel.DataAnnotations;

namespace TaskPortal.Api.DTOs;

public class TaskDto
{
    public int TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Priority { get; set; } = "Medium";
    public DateTime? DueDate { get; set; }
    public decimal? EstimatedHours { get; set; }
    public string? Assignee { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string CategoryColor { get; set; } = "#4F46E5";
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string StatusColor { get; set; } = "#64748B";
    public bool IsCompletedState { get; set; }
    public bool IsOverdue { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateTaskRequest
{
    [Required(ErrorMessage = "Task title is required.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Task title must be between 3 and 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Priority is required.")]
    [RegularExpression(@"^(Low|Medium|High|Critical)$", ErrorMessage = "Priority must be Low, Medium, High, or Critical.")]
    public string Priority { get; set; } = "Medium";

    public DateTime? DueDate { get; set; }

    [Range(0, 9999.99, ErrorMessage = "Estimated hours must be between 0 and 9999.99.")]
    public decimal? EstimatedHours { get; set; }

    [StringLength(120, ErrorMessage = "Assignee name cannot exceed 120 characters.")]
    public string? Assignee { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "A valid category must be selected.")]
    public int CategoryId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "A valid status must be selected.")]
    public int StatusId { get; set; }
}

public class UpdateTaskRequest : CreateTaskRequest
{
}

public class UpdateTaskStatusRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "A valid statusId is required.")]
    public int StatusId { get; set; }
}

public class TaskQueryParameters
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public int? StatusId { get; set; }
    public string? Priority { get; set; }
    public string SortBy { get; set; } = "updatedAt";
    public string SortDir { get; set; } = "desc";
    public string GroupBy { get; set; } = "none";
}

public class TaskGroupDto
{
    public string GroupKey { get; set; } = string.Empty;
    public string GroupLabel { get; set; } = string.Empty;
    public string? AccentColor { get; set; }
    public int Count { get; set; }
    public decimal TotalEstimatedHours { get; set; }
    public List<TaskDto> Tasks { get; set; } = new();
}

public class StatusSummaryDto
{
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#64748B";
    public int DisplayOrder { get; set; }
    public bool IsCompletedState { get; set; }
    public int TaskCount { get; set; }
    public decimal TotalEstimatedHours { get; set; }
    public int OverdueCount { get; set; }
}

public class DashboardSummaryDto
{
    public int TotalTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int OpenTasks { get; set; }
    public int OverdueTasks { get; set; }
    public decimal TotalEstimatedHours { get; set; }
    public List<StatusSummaryDto> ByStatus { get; set; } = new();
}
