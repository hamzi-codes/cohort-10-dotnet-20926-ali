using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TaskManagement.Api.Auth;
using TaskManagement.Api.Data;
using TaskManagement.Api.Dtos;
using TaskManagement.Api.Entities;
using TaskManagement.Api.Exceptions;
using TaskManagement.Api.Services;

namespace TaskManagement.Api.Tests.Services;

public class AuthServiceRaceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public AuthServiceRaceTests()
    {
        _connection.Open();
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    private AppDbContext CreateContext(params IInterceptor[] interceptors) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(interceptors)
            .Options);

    /// <summary>Inserts the same email just before the service saves, like a second request would.</summary>
    private sealed class CompetingInsert(Func<AppDbContext> createContext) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await using var other = createContext();
            other.Users.Add(new User { FullName = "First", Email = "race@example.com", PasswordHash = "x" });
            await other.SaveChangesAsync(cancellationToken);
            return result;
        }
    }

    [Fact]
    public async Task Register_WhenEmailIsTakenDuringSave_ThrowsConflict()
    {
        await using var db = CreateContext(new CompetingInsert(() => CreateContext()));
        var settings = new JwtSettings { Issuer = "test", Audience = "test", Key = "unit-test-signing-key-0123456789abcdef" };
        var service = new AuthService(db, new PasswordHasher<User>(),
            new JwtTokenService(Options.Create(settings), TimeProvider.System), NullLogger<AuthService>.Instance);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.RegisterAsync(new RegisterRequest("Jane Doe", "race@example.com", "Passw0rd!")));
    }

    public void Dispose()
    {
        _connection.Dispose();
        GC.SuppressFinalize(this);
    }
}
