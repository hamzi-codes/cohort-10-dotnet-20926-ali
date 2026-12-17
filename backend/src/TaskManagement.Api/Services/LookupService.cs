using Microsoft.EntityFrameworkCore;
using TaskManagement.Api.Data;
using TaskManagement.Api.Dtos;

namespace TaskManagement.Api.Services;

public class LookupService(AppDbContext db) : ILookupService
{
    public async Task<IReadOnlyList<UserLookupDto>> UsersAsync(CancellationToken cancellationToken = default) =>
        await db.Users.AsNoTracking()
            .OrderBy(u => u.FullName).ThenBy(u => u.Id)
            .Select(u => new UserLookupDto(u.Id, u.FullName))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CategoryDto>> CategoriesAsync(CancellationToken cancellationToken = default) =>
        await db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name))
            .ToListAsync(cancellationToken);
}
