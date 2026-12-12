using TaskPortal.Api.DTOs;

namespace TaskPortal.Api.Services.Interfaces;

public interface ITaskService
{
    Task<List<TaskDto>> GetTasksAsync(TaskQueryParameters query, CancellationToken cancellationToken = default);
    Task<List<TaskGroupDto>> GetGroupedTasksAsync(TaskQueryParameters query, CancellationToken cancellationToken = default);
    Task<TaskDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken = default);
    Task<TaskDto> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDto> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDto> UpdateStatusAsync(int id, UpdateTaskStatusRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
