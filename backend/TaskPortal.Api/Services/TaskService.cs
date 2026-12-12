using Microsoft.EntityFrameworkCore;
using TaskPortal.Api.Data;
using TaskPortal.Api.DTOs;
using TaskPortal.Api.Exceptions;
using TaskPortal.Api.Models;
using TaskPortal.Api.Services.Interfaces;

namespace TaskPortal.Api.Services;

public class TaskService : ITaskService
{
    private static readonly string[] AllowedPriorities = ["Low", "Medium", "High", "Critical"];

    private readonly AppDbContext _context;

    public TaskService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<TaskDto>> GetTasksAsync(TaskQueryParameters query, CancellationToken cancellationToken = default)
    {
        var tasksQuery = BuildFilteredAndSortedQuery(query);
        var now = DateTime.UtcNow;

        return await tasksQuery
            .Select(t => new TaskDto
            {
                TaskId = t.TaskId,
                Title = t.Title,
                Description = t.Description,
                Priority = t.Priority,
                DueDate = t.DueDate,
                EstimatedHours = t.EstimatedHours,
                Assignee = t.Assignee,
                CategoryId = t.CategoryId,
                CategoryName = t.Category!.Name,
                CategoryColor = t.Category.ColorHex,
                StatusId = t.StatusId,
                StatusName = t.Status!.Name,
                StatusColor = t.Status.ColorHex,
                IsCompletedState = t.Status.IsCompletedState,
                IsOverdue = t.DueDate != null && t.DueDate < now && !t.Status.IsCompletedState,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<TaskGroupDto>> GetGroupedTasksAsync(TaskQueryParameters query, CancellationToken cancellationToken = default)
    {
        var tasks = await GetTasksAsync(query, cancellationToken);
        var groupBy = (query.GroupBy ?? "none").Trim().ToLowerInvariant();

        return groupBy switch
        {
            "category" => tasks
                .GroupBy(t => new { t.CategoryId, t.CategoryName, t.CategoryColor })
                .OrderBy(g => g.Key.CategoryName)
                .Select(g => new TaskGroupDto
                {
                    GroupKey = g.Key.CategoryId.ToString(),
                    GroupLabel = g.Key.CategoryName,
                    AccentColor = g.Key.CategoryColor,
                    Count = g.Count(),
                    TotalEstimatedHours = g.Sum(x => x.EstimatedHours ?? 0m),
                    Tasks = g.ToList()
                })
                .ToList(),

            "status" => tasks
                .GroupBy(t => new { t.StatusId, t.StatusName, t.StatusColor })
                .OrderBy(g => g.Key.StatusName)
                .Select(g => new TaskGroupDto
                {
                    GroupKey = g.Key.StatusId.ToString(),
                    GroupLabel = g.Key.StatusName,
                    AccentColor = g.Key.StatusColor,
                    Count = g.Count(),
                    TotalEstimatedHours = g.Sum(x => x.EstimatedHours ?? 0m),
                    Tasks = g.ToList()
                })
                .ToList(),

            "priority" => tasks
                .GroupBy(t => t.Priority)
                .OrderBy(g => GetPriorityRank(g.Key))
                .Select(g => new TaskGroupDto
                {
                    GroupKey = g.Key,
                    GroupLabel = $"{g.Key} Priority",
                    AccentColor = GetPriorityAccentColor(g.Key),
                    Count = g.Count(),
                    TotalEstimatedHours = g.Sum(x => x.EstimatedHours ?? 0m),
                    Tasks = g.ToList()
                })
                .ToList(),

            _ =>
            [
                new TaskGroupDto
                {
                    GroupKey = "all",
                    GroupLabel = "All Work Items",
                    AccentColor = "#4F46E5",
                    Count = tasks.Count,
                    TotalEstimatedHours = tasks.Sum(x => x.EstimatedHours ?? 0m),
                    Tasks = tasks
                }
            ]
        };
    }

    public async Task<TaskDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var task = await _context.Tasks
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.Status)
            .Where(t => t.TaskId == id)
            .Select(t => new TaskDto
            {
                TaskId = t.TaskId,
                Title = t.Title,
                Description = t.Description,
                Priority = t.Priority,
                DueDate = t.DueDate,
                EstimatedHours = t.EstimatedHours,
                Assignee = t.Assignee,
                CategoryId = t.CategoryId,
                CategoryName = t.Category!.Name,
                CategoryColor = t.Category.ColorHex,
                StatusId = t.StatusId,
                StatusName = t.Status!.Name,
                StatusColor = t.Status.ColorHex,
                IsCompletedState = t.Status.IsCompletedState,
                IsOverdue = t.DueDate != null && t.DueDate < now && !t.Status.IsCompletedState,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        return task ?? throw new NotFoundException($"Task with ID {id} was not found.");
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken = default)
    {
        // Execute SQL Server stored procedure for per-status aggregation
        var statusSummaries = await _context.Database
            .SqlQueryRaw<StatusSummaryDto>("EXEC dbo.usp_GetTaskSummaryByStatus")
            .ToListAsync(cancellationToken);

        var totalTasks = statusSummaries.Sum(s => s.TaskCount);
        var completedTasks = statusSummaries.Where(s => s.IsCompletedState).Sum(s => s.TaskCount);
        var overdueTasks = statusSummaries.Sum(s => s.OverdueCount);
        var totalEstimatedHours = statusSummaries.Sum(s => s.TotalEstimatedHours);

        return new DashboardSummaryDto
        {
            TotalTasks = totalTasks,
            CompletedTasks = completedTasks,
            OpenTasks = totalTasks - completedTasks,
            OverdueTasks = overdueTasks,
            TotalEstimatedHours = totalEstimatedHours,
            ByStatus = statusSummaries
        };
    }

    public async Task<TaskDto> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateForeignKeysAndPriorityAsync(request.CategoryId, request.StatusId, request.Priority, cancellationToken);

        var now = DateTime.UtcNow;
        var entity = new WorkTask
        {
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Priority = NormalizePriority(request.Priority),
            DueDate = request.DueDate,
            EstimatedHours = request.EstimatedHours,
            Assignee = string.IsNullOrWhiteSpace(request.Assignee) ? null : request.Assignee.Trim(),
            CategoryId = request.CategoryId,
            StatusId = request.StatusId,
            CreatedAt = now,
            UpdatedAt = now
        };

        _context.Tasks.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(entity.TaskId, cancellationToken);
    }

    public async Task<TaskDto> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Tasks
            .FirstOrDefaultAsync(t => t.TaskId == id, cancellationToken)
            ?? throw new NotFoundException($"Task with ID {id} was not found.");

        await ValidateForeignKeysAndPriorityAsync(request.CategoryId, request.StatusId, request.Priority, cancellationToken);

        entity.Title = request.Title.Trim();
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        entity.Priority = NormalizePriority(request.Priority);
        entity.DueDate = request.DueDate;
        entity.EstimatedHours = request.EstimatedHours;
        entity.Assignee = string.IsNullOrWhiteSpace(request.Assignee) ? null : request.Assignee.Trim();
        entity.CategoryId = request.CategoryId;
        entity.StatusId = request.StatusId;
        entity.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(entity.TaskId, cancellationToken);
    }

    public async Task<TaskDto> UpdateStatusAsync(int id, UpdateTaskStatusRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Tasks
            .FirstOrDefaultAsync(t => t.TaskId == id, cancellationToken)
            ?? throw new NotFoundException($"Task with ID {id} was not found.");

        var statusExists = await _context.Statuses
            .AnyAsync(s => s.StatusId == request.StatusId, cancellationToken);

        if (!statusExists)
        {
            throw new DomainValidationException(
                "Invalid status selection.",
                new Dictionary<string, string[]>
                {
                    ["StatusId"] = [$"Status with ID {request.StatusId} does not exist."]
                });
        }

        entity.StatusId = request.StatusId;
        entity.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(entity.TaskId, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Tasks
            .FirstOrDefaultAsync(t => t.TaskId == id, cancellationToken)
            ?? throw new NotFoundException($"Task with ID {id} was not found.");

        _context.Tasks.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<WorkTask> BuildFilteredAndSortedQuery(TaskQueryParameters query)
    {
        IQueryable<WorkTask> q = _context.Tasks
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.Status);

        if (query.CategoryId.HasValue)
        {
            q = q.Where(t => t.CategoryId == query.CategoryId.Value);
        }

        if (query.StatusId.HasValue)
        {
            q = q.Where(t => t.StatusId == query.StatusId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Priority))
        {
            var priority = query.Priority.Trim();
            q = q.Where(t => t.Priority.ToLower() == priority.ToLower());
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(t =>
                t.Title.ToLower().Contains(term) ||
                (t.Description != null && t.Description.ToLower().Contains(term)) ||
                (t.Assignee != null && t.Assignee.ToLower().Contains(term)) ||
                t.Category!.Name.ToLower().Contains(term) ||
                t.Status!.Name.ToLower().Contains(term));
        }

        var sortBy = (query.SortBy ?? "updatedAt").Trim().ToLowerInvariant();
        var descending = string.Equals(query.SortDir, "desc", StringComparison.OrdinalIgnoreCase);

        q = (sortBy, descending) switch
        {
            ("title", false) => q.OrderBy(t => t.Title).ThenBy(t => t.TaskId),
            ("title", true) => q.OrderByDescending(t => t.Title).ThenByDescending(t => t.TaskId),

            ("priority", false) => q.OrderBy(t =>
                t.Priority == "Critical" ? 1 :
                t.Priority == "High" ? 2 :
                t.Priority == "Medium" ? 3 : 4).ThenBy(t => t.DueDate ?? DateTime.MaxValue),
            ("priority", true) => q.OrderByDescending(t =>
                t.Priority == "Critical" ? 1 :
                t.Priority == "High" ? 2 :
                t.Priority == "Medium" ? 3 : 4).ThenBy(t => t.DueDate ?? DateTime.MaxValue),

            ("duedate", false) => q.OrderBy(t => t.DueDate == null).ThenBy(t => t.DueDate).ThenBy(t => t.TaskId),
            ("duedate", true) => q.OrderBy(t => t.DueDate == null).ThenByDescending(t => t.DueDate).ThenByDescending(t => t.TaskId),

            ("createdat", false) => q.OrderBy(t => t.CreatedAt),
            ("createdat", true) => q.OrderByDescending(t => t.CreatedAt),

            ("category", false) => q.OrderBy(t => t.Category!.Name).ThenBy(t => t.Title),
            ("category", true) => q.OrderByDescending(t => t.Category!.Name).ThenBy(t => t.Title),

            ("status", false) => q.OrderBy(t => t.Status!.DisplayOrder).ThenBy(t => t.Title),
            ("status", true) => q.OrderByDescending(t => t.Status!.DisplayOrder).ThenBy(t => t.Title),

            ("updatedat", false) => q.OrderBy(t => t.UpdatedAt),
            _ => q.OrderByDescending(t => t.UpdatedAt)
        };

        return q;
    }

    private async Task ValidateForeignKeysAndPriorityAsync(
        int categoryId,
        int statusId,
        string priority,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (!await _context.Categories.AnyAsync(c => c.CategoryId == categoryId, cancellationToken))
        {
            errors["CategoryId"] = [$"Category with ID {categoryId} does not exist."];
        }

        if (!await _context.Statuses.AnyAsync(s => s.StatusId == statusId, cancellationToken))
        {
            errors["StatusId"] = [$"Status with ID {statusId} does not exist."];
        }

        if (!AllowedPriorities.Any(p => p.Equals(priority.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            errors["Priority"] = ["Priority must be one of: Low, Medium, High, Critical."];
        }

        if (errors.Count > 0)
        {
            throw new DomainValidationException("One or more task fields failed server-side validation.", errors);
        }
    }

    private static string NormalizePriority(string priority)
    {
        return AllowedPriorities.First(p => p.Equals(priority.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static int GetPriorityRank(string priority) => priority switch
    {
        "Critical" => 1,
        "High" => 2,
        "Medium" => 3,
        "Low" => 4,
        _ => 5
    };

    private static string GetPriorityAccentColor(string priority) => priority switch
    {
        "Critical" => "#DC2626",
        "High" => "#EA580C",
        "Medium" => "#2563EB",
        "Low" => "#64748B",
        _ => "#64748B"
    };
}
