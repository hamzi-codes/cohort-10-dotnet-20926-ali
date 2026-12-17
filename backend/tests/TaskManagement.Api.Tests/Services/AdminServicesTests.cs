using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using TaskManagement.Api.Data;
using TaskManagement.Api.Dtos;
using TaskManagement.Api.Entities;
using TaskManagement.Api.Exceptions;
using TaskManagement.Api.Services;
using TaskManagement.Api.Tests.Infrastructure;

namespace TaskManagement.Api.Tests.Services;

public sealed class AdminServicesTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly AppDbContext _db;

    public AdminServicesTests()
    {
        _db = _database.CreateContext();
        _db.Users.Add(new User { Id = 1, FullName = "Admin", Email = "admin@example.com", PasswordHash = "x", Role = UserRole.Admin });
        _db.Users.Add(new User { Id = 2, FullName = "Sam", Email = "sam@example.com", PasswordHash = "x" });
        _db.SaveChanges();
    }

    private UserService Users() => new(_db, NullLogger<UserService>.Instance);

    private CategoryService Categories() => new(_db, NullLogger<CategoryService>.Instance);

    private AdminSeeder Seeder(string email, string password) => new(
        _db,
        new PasswordHasher<User>(),
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Admin:Email"] = email, ["Admin:Password"] = password })
            .Build(),
        NullLogger<AdminSeeder>.Instance);

    [Theory]
    [InlineData(1, true, 1)]
    [InlineData(2, false, 1)]
    public async Task ChangeRole_IsRefused(int callerId, bool isAdmin, int targetId)
    {
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Users().ChangeRoleAsync(new Caller(callerId, isAdmin), targetId, UserRole.User));
    }

    [Fact]
    public async Task ChangeRole_UpdatesAnotherUser()
    {
        var user = await Users().ChangeRoleAsync(new Caller(1, true), 2, UserRole.Admin);

        Assert.Equal(UserRole.Admin, user.Role);
        await Assert.ThrowsAsync<NotFoundException>(() => Users().ChangeRoleAsync(new Caller(1, true), 99, UserRole.User));
    }

    [Fact]
    public async Task DeletingACategory_LeavesItsTasksWithoutOne()
    {
        _db.Tasks.Add(new TaskItem { Title = "Task", CreatedById = 2, CategoryId = 1 });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        await Categories().DeleteAsync(1);

        await using var fresh = _database.CreateContext();
        Assert.Null((await fresh.Tasks.SingleAsync()).CategoryId);
    }

    [Fact]
    public async Task Category_CanKeepItsOwnNameButNotTakeAnother()
    {
        var kept = await Categories().UpdateAsync(1, new CategoryRequest("Work", "Office"));

        Assert.Equal("Office", kept.Description);
        await Assert.ThrowsAsync<ConflictException>(() => Categories().UpdateAsync(1, new CategoryRequest("PERSONAL")));
    }

    [Fact]
    public async Task Seeder_CreatesTheAdminOnce()
    {
        var seeder = Seeder("Boss@Example.com", "Passw0rd!");

        await seeder.SeedAsync();
        await seeder.SeedAsync();

        var boss = await _db.Users.SingleAsync(u => u.Email == "boss@example.com");
        Assert.Equal(UserRole.Admin, boss.Role);
    }

    [Theory]
    [InlineData("sam@example.com", "Passw0rd!")]
    [InlineData("new@example.com", "short")]
    public async Task Seeder_DoesNotPromoteOrAcceptWeakPasswords(string email, string password)
    {
        await Seeder(email, password).SeedAsync();

        Assert.Equal(1, await _db.Users.CountAsync(u => u.Role == UserRole.Admin));
    }

    public void Dispose()
    {
        _db.Dispose();
        _database.Dispose();
    }
}
