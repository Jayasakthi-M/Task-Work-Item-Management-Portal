using TaskPortal.Api.DTOs;

namespace TaskPortal.Api.Services.Interfaces;

public interface IStatusService
{
    Task<List<StatusDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<StatusDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<StatusDto> CreateAsync(CreateStatusRequest request, CancellationToken cancellationToken = default);
    Task<StatusDto> UpdateAsync(int id, UpdateStatusRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
