using Microsoft.EntityFrameworkCore;
using TaskPortal.Api.Data;
using TaskPortal.Api.DTOs;
using TaskPortal.Api.Exceptions;
using TaskPortal.Api.Models;
using TaskPortal.Api.Services.Interfaces;

namespace TaskPortal.Api.Services;

public class StatusService : IStatusService
{
    private readonly AppDbContext _context;

    public StatusService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<StatusDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Statuses
            .AsNoTracking()
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Name)
            .Select(s => new StatusDto
            {
                StatusId = s.StatusId,
                Name = s.Name,
                Description = s.Description,
                DisplayOrder = s.DisplayOrder,
                ColorHex = s.ColorHex,
                IsCompletedState = s.IsCompletedState,
                TaskCount = s.Tasks.Count,
                CreatedAt = s.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<StatusDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var status = await _context.Statuses
            .AsNoTracking()
            .Where(s => s.StatusId == id)
            .Select(s => new StatusDto
            {
                StatusId = s.StatusId,
                Name = s.Name,
                Description = s.Description,
                DisplayOrder = s.DisplayOrder,
                ColorHex = s.ColorHex,
                IsCompletedState = s.IsCompletedState,
                TaskCount = s.Tasks.Count,
                CreatedAt = s.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        return status ?? throw new NotFoundException($"Status with ID {id} was not found.");
    }

    public async Task<StatusDto> CreateAsync(CreateStatusRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedName = request.Name.Trim();
        var exists = await _context.Statuses
            .AnyAsync(s => s.Name.ToLower() == normalizedName.ToLower(), cancellationToken);

        if (exists)
        {
            throw new ConflictException($"A status named '{normalizedName}' already exists.");
        }

        var entity = new WorkStatus
        {
            Name = normalizedName,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            DisplayOrder = request.DisplayOrder,
            ColorHex = request.ColorHex.Trim().ToUpperInvariant(),
            IsCompletedState = request.IsCompletedState,
            CreatedAt = DateTime.UtcNow
        };

        _context.Statuses.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(entity.StatusId, cancellationToken);
    }

    public async Task<StatusDto> UpdateAsync(int id, UpdateStatusRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Statuses
            .FirstOrDefaultAsync(s => s.StatusId == id, cancellationToken)
            ?? throw new NotFoundException($"Status with ID {id} was not found.");

        var normalizedName = request.Name.Trim();
        var duplicate = await _context.Statuses
            .AnyAsync(s => s.StatusId != id && s.Name.ToLower() == normalizedName.ToLower(), cancellationToken);

        if (duplicate)
        {
            throw new ConflictException($"Another status named '{normalizedName}' already exists.");
        }

        entity.Name = normalizedName;
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        entity.DisplayOrder = request.DisplayOrder;
        entity.ColorHex = request.ColorHex.Trim().ToUpperInvariant();
        entity.IsCompletedState = request.IsCompletedState;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(entity.StatusId, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Statuses
            .FirstOrDefaultAsync(s => s.StatusId == id, cancellationToken)
            ?? throw new NotFoundException($"Status with ID {id} was not found.");

        var linkedTaskCount = await _context.Tasks
            .CountAsync(t => t.StatusId == id, cancellationToken);

        if (linkedTaskCount > 0)
        {
            throw new ConflictException(
                $"Cannot delete status '{entity.Name}' because {linkedTaskCount} task(s) currently use it. Reassign those tasks first.");
        }

        _context.Statuses.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
