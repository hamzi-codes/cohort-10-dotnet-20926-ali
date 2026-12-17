using Microsoft.EntityFrameworkCore;
using TaskManagement.Api.Data;
using TaskManagement.Api.Dtos;
using TaskManagement.Api.Entities;
using TaskManagement.Api.Exceptions;

namespace TaskManagement.Api.Services;

public class UserService(AppDbContext db, ILogger<UserService> logger) : IUserService
{
    public async Task<IReadOnlyList<UserLookupDto>> LookupAsync(CancellationToken cancellationToken = default) =>
        await db.Users.AsNoTracking()
            .OrderBy(u => u.FullName).ThenBy(u => u.Id)
            .Select(u => new UserLookupDto(u.Id, u.FullName))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Users.AsNoTracking()
            .OrderBy(u => u.FullName).ThenBy(u => u.Id)
            .Select(u => new UserDto(u.Id, u.FullName, u.Email, u.Role, u.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task<UserDto> GetAsync(int id, CancellationToken cancellationToken = default) =>
        ToDto(await FindAsync(id, cancellationToken));

    public async Task<UserDto> ChangeRoleAsync(Caller caller, int id, UserRole role, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(caller);
        if (!caller.IsAdmin)
        {
            throw new ForbiddenException("Only an admin can change roles.");
        }

        // Keeps at least one admin: nobody can remove their own role.
        if (caller.Id == id)
        {
            throw new ForbiddenException("You cannot change your own role.");
        }

        var user = await FindAsync(id, cancellationToken);
        user.Role = role;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User {AdminId} set the role of user {UserId} to {Role}", caller.Id, id, role);
        return ToDto(user);
    }

    private async Task<User> FindAsync(int id, CancellationToken cancellationToken) =>
        await db.Users.SingleOrDefaultAsync(u => u.Id == id, cancellationToken)
        ?? throw new NotFoundException($"User {id} was not found.");

    private static UserDto ToDto(User u) => new(u.Id, u.FullName, u.Email, u.Role, u.CreatedAt);
}
