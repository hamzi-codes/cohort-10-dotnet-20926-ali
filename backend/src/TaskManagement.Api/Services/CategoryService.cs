using Microsoft.EntityFrameworkCore;
using TaskManagement.Api.Data;
using TaskManagement.Api.Dtos;
using TaskManagement.Api.Entities;
using TaskManagement.Api.Exceptions;

namespace TaskManagement.Api.Services;

public class CategoryService(AppDbContext db, ILogger<CategoryService> logger) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Description))
            .ToListAsync(cancellationToken);

    public async Task<CategoryDto> CreateAsync(CategoryRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var category = new Category { Name = request.Name.Trim(), Description = Clean(request.Description) };
        db.Categories.Add(category);
        await SaveAsync(category, cancellationToken);

        logger.LogInformation("Created category {CategoryId}", category.Id);
        return ToDto(category);
    }

    public async Task<CategoryDto> UpdateAsync(int id, CategoryRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var category = await FindAsync(id, cancellationToken);
        category.Name = request.Name.Trim();
        category.Description = Clean(request.Description);
        await SaveAsync(category, cancellationToken);

        logger.LogInformation("Updated category {CategoryId}", id);
        return ToDto(category);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        db.Categories.Remove(await FindAsync(id, cancellationToken));
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Deleted category {CategoryId}", id);
    }

    private async Task<Category> FindAsync(int id, CancellationToken cancellationToken) =>
        await db.Categories.SingleOrDefaultAsync(c => c.Id == id, cancellationToken)
        ?? throw new NotFoundException($"Category {id} was not found.");

    private async Task SaveAsync(Category category, CancellationToken cancellationToken)
    {
        var name = category.Name.ToLowerInvariant();
        if (await db.Categories.AnyAsync(c => c.Id != category.Id && c.Name.ToLower() == name, cancellationToken))
        {
            throw new ConflictException("A category with this name already exists.");
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static CategoryDto ToDto(Category c) => new(c.Id, c.Name, c.Description);
}
