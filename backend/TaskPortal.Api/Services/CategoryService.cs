using Microsoft.EntityFrameworkCore;
using TaskPortal.Api.Data;
using TaskPortal.Api.DTOs;
using TaskPortal.Api.Exceptions;
using TaskPortal.Api.Models;
using TaskPortal.Api.Services.Interfaces;

namespace TaskPortal.Api.Services;

public class CategoryService : ICategoryService
{
    private readonly AppDbContext _context;

    public CategoryService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto
            {
                CategoryId = c.CategoryId,
                Name = c.Name,
                Description = c.Description,
                ColorHex = c.ColorHex,
                TaskCount = c.Tasks.Count,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<CategoryDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories
            .AsNoTracking()
            .Where(c => c.CategoryId == id)
            .Select(c => new CategoryDto
            {
                CategoryId = c.CategoryId,
                Name = c.Name,
                Description = c.Description,
                ColorHex = c.ColorHex,
                TaskCount = c.Tasks.Count,
                CreatedAt = c.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        return category ?? throw new NotFoundException($"Category with ID {id} was not found.");
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedName = request.Name.Trim();
        var exists = await _context.Categories
            .AnyAsync(c => c.Name.ToLower() == normalizedName.ToLower(), cancellationToken);

        if (exists)
        {
            throw new ConflictException($"A category named '{normalizedName}' already exists.");
        }

        var entity = new Category
        {
            Name = normalizedName,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            ColorHex = request.ColorHex.Trim().ToUpperInvariant(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Categories.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(entity.CategoryId, cancellationToken);
    }

    public async Task<CategoryDto> UpdateAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Categories
            .FirstOrDefaultAsync(c => c.CategoryId == id, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {id} was not found.");

        var normalizedName = request.Name.Trim();
        var duplicate = await _context.Categories
            .AnyAsync(c => c.CategoryId != id && c.Name.ToLower() == normalizedName.ToLower(), cancellationToken);

        if (duplicate)
        {
            throw new ConflictException($"Another category named '{normalizedName}' already exists.");
        }

        entity.Name = normalizedName;
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        entity.ColorHex = request.ColorHex.Trim().ToUpperInvariant();

        await _context.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(entity.CategoryId, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Categories
            .FirstOrDefaultAsync(c => c.CategoryId == id, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {id} was not found.");

        var linkedTaskCount = await _context.Tasks
            .CountAsync(t => t.CategoryId == id, cancellationToken);

        if (linkedTaskCount > 0)
        {
            throw new ConflictException(
                $"Cannot delete category '{entity.Name}' because {linkedTaskCount} task(s) are assigned to it. Reassign or delete those tasks first.");
        }

        _context.Categories.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
