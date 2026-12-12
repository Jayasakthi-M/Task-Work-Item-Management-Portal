using Microsoft.AspNetCore.Mvc;
using TaskPortal.Api.DTOs;
using TaskPortal.Api.Services.Interfaces;

namespace TaskPortal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService)
    {
        _taskService = taskService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<TaskDto>>>> GetAll(
        [FromQuery] TaskQueryParameters query,
        CancellationToken cancellationToken)
    {
        var tasks = await _taskService.GetTasksAsync(query, cancellationToken);
        return Ok(ApiResponse<List<TaskDto>>.Ok(tasks, $"Retrieved {tasks.Count} task(s)."));
    }

    [HttpGet("grouped")]
    public async Task<ActionResult<ApiResponse<List<TaskGroupDto>>>> GetGrouped(
        [FromQuery] TaskQueryParameters query,
        CancellationToken cancellationToken)
    {
        var groups = await _taskService.GetGroupedTasksAsync(query, cancellationToken);
        return Ok(ApiResponse<List<TaskGroupDto>>.Ok(groups, "Grouped tasks retrieved successfully."));
    }

    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponse<DashboardSummaryDto>>> GetSummary(CancellationToken cancellationToken)
    {
        var summary = await _taskService.GetDashboardSummaryAsync(cancellationToken);
        return Ok(ApiResponse<DashboardSummaryDto>.Ok(summary, "Dashboard summary retrieved successfully."));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<TaskDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var task = await _taskService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<TaskDto>.Ok(task, "Task retrieved successfully."));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<TaskDto>>> Create(
        [FromBody] CreateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _taskService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetById),
            new { id = created.TaskId },
            ApiResponse<TaskDto>.Ok(created, $"Task '{created.Title}' created successfully."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<TaskDto>>> Update(
        int id,
        [FromBody] UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _taskService.UpdateAsync(id, request, cancellationToken);
        return Ok(ApiResponse<TaskDto>.Ok(updated, $"Task '{updated.Title}' updated successfully."));
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<ApiResponse<TaskDto>>> UpdateStatus(
        int id,
        [FromBody] UpdateTaskStatusRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _taskService.UpdateStatusAsync(id, request, cancellationToken);
        return Ok(ApiResponse<TaskDto>.Ok(updated, $"Task status updated to '{updated.StatusName}'."));
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<object?>>> Delete(int id, CancellationToken cancellationToken)
    {
        await _taskService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Task deleted successfully."));
    }
}
