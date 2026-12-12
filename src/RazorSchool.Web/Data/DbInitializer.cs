using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RazorSchool.Web.Models;
using RazorSchool.Web.Security;

namespace RazorSchool.Web.Data;

/// <summary>
/// Brings the database up to date (applies EF Core migrations) and inserts seed data.
/// Runs once at startup, see <see cref="DbInitializerExtensions.InitializeDatabaseAsync"/>.
/// </summary>
public sealed partial class DbInitializer(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<SeedOptions> options,
    TimeProvider clock,
    ILogger<DbInitializer> logger)
{
    private readonly SeedOptions _options = options.Value;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);

        await EnsureRolesAsync();
        await EnsureAccountsAsync();

        if (_options.SampleCourses)
        {
            await EnsureCoursesAsync(cancellationToken);
        }
    }

    private async Task EnsureRolesAsync()
    {
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private async Task EnsureAccountsAsync()
    {
        foreach (var account in _options.Accounts)
        {
            if (await userManager.FindByEmailAsync(account.Email) is not null)
            {
                continue;
            }

            var user = new ApplicationUser
            {
                UserName = account.Email,
                Email = account.Email,
                EmailConfirmed = true,
                DisplayName = account.DisplayName,
                RegisteredAtUtc = clock.GetUtcNow().UtcDateTime,
            };

            var result = await userManager.CreateAsync(user, account.Password);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Could not seed account '{account.Email}': {errors}");
            }

            // Every account is a member; the admin is also in the Admin role.
            await userManager.AddToRoleAsync(user, Roles.Member);
            if (account.Role == Roles.Admin)
            {
                await userManager.AddToRoleAsync(user, Roles.Admin);
            }

            LogAccountSeeded(account.Email, account.Role);
        }
    }

    private async Task EnsureCoursesAsync(CancellationToken cancellationToken)
    {
        if (await db.Courses.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var courses = SampleCourses.Create(now);
        db.Courses.AddRange(courses);
        await db.SaveChangesAsync(cancellationToken);

        LogCoursesSeeded(courses.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded account {Email} with role {Role}")]
    private partial void LogAccountSeeded(string email, string role);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded {Count} sample courses")]
    private partial void LogCoursesSeeded(int count);
}

public static class DbInitializerExtensions
{
    /// <summary>
    /// The app's root service provider cannot hand out scoped services such as the DbContext,
    /// so we create a scope just for the initialization work.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var initializer = scope.ServiceProvider.GetRequiredService<DbInitializer>();
        await initializer.InitializeAsync(app.Lifetime.ApplicationStopping);
    }
}
