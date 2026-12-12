using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RazorSchool.Web.Data;
using RazorSchool.Web.Models;

namespace RazorSchool.Tests.Infrastructure;

/// <summary>
/// A real SQLite database that lives in memory for as long as the connection is open.
/// Unlike EF Core's InMemory provider it runs real SQL, enforces foreign keys and unique indexes,
/// and supports LIKE, so unit tests behave like production.
/// </summary>
public sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    private SqliteTestDatabase()
    {
    }

    public static async Task<SqliteTestDatabase> CreateAsync()
    {
        var database = new SqliteTestDatabase();
        await database._connection.OpenAsync();

        await using var db = database.CreateContext();
        await db.Database.MigrateAsync(); // the real migrations, not EnsureCreated
        return database;
    }

    /// <summary>A new DbContext on the same in-memory database (use one per "request").</summary>
    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public async Task<ApplicationUser> AddUserAsync(string id, string displayName = "Test User")
    {
        await using var db = CreateContext();
        var user = new ApplicationUser
        {
            Id = id,
            UserName = $"{id}@test.local",
            NormalizedUserName = $"{id}@TEST.LOCAL",
            Email = $"{id}@test.local",
            DisplayName = displayName,
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public async Task<Course> AddCourseAsync(string title, bool published = true, CourseLevel level = CourseLevel.Beginner, int hours = 3)
    {
        await using var db = CreateContext();
        var course = new Course
        {
            Title = title,
            Summary = $"Summary of {title}",
            Level = level,
            DurationHours = hours,
            IsPublished = published,
            CreatedAtUtc = DateTime.UtcNow,
        };
        db.Courses.Add(course);
        await db.SaveChangesAsync();
        return course;
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
