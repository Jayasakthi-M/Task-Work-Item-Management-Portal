using Microsoft.AspNetCore.Mvc;
using TaskPortal.Api.DTOs;
using TaskPortal.Api.Services.Interfaces;

namespace TaskPortal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StatusesController : ControllerBase
{
    private readonly IStatusService _statusService;

    public StatusesController(IStatusService statusService)
    {
        _statusService = statusService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<StatusDto>>>> GetAll(CancellationToken cancellationToken)
    {
        var statuses = await _statusService.GetAllAsync(cancellationToken);
        return Ok(ApiResponse<List<StatusDto>>.Ok(statuses, "Statuses retrieved successfully."));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<StatusDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var status = await _statusService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<StatusDto>.Ok(status, "Status retrieved successfully."));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<StatusDto>>> Create(
        [FromBody] CreateStatusRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _statusService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetById),
            new { id = created.StatusId },
            ApiResponse<StatusDto>.Ok(created, $"Status '{created.Name}' created successfully."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<StatusDto>>> Update(
        int id,
        [FromBody] UpdateStatusRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _statusService.UpdateAsync(id, request, cancellationToken);
        return Ok(ApiResponse<StatusDto>.Ok(updated, $"Status '{updated.Name}' updated successfully."));
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<object?>>> Delete(int id, CancellationToken cancellationToken)
    {
        await _statusService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Status deleted successfully."));
    }
}
