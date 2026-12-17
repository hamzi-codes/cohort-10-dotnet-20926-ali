using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Api.Entities;

namespace TaskManagement.Api.Data;

/// <summary>Creates the first admin from the "Admin" configuration section, if one is set.</summary>
public class AdminSeeder(
    AppDbContext db,
    IPasswordHasher<User> passwordHasher,
    IConfiguration configuration,
    ILogger<AdminSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var email = configuration["Admin:Email"]?.Trim().ToLowerInvariant();
        var password = configuration["Admin:Password"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            return;
        }

        if (password.Length < 8)
        {
            logger.LogWarning("Admin account not created: Admin:Password needs at least 8 characters");
            return;
        }

        // An existing account is left alone: whoever registered it may not be the operator.
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            return;
        }

        var admin = new User { FullName = "Administrator", Email = email, Role = UserRole.Admin };
        admin.PasswordHash = passwordHasher.HashPassword(admin, password);
        db.Users.Add(admin);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Created admin account {UserId}", admin.Id);
    }
}
