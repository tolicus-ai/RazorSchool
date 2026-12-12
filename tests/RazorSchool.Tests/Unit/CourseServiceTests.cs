using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using RazorSchool.Tests.Infrastructure;
using RazorSchool.Web.Models;
using RazorSchool.Web.Services.Courses;

namespace RazorSchool.Tests.Unit;

public sealed class CourseServiceTests : IAsyncLifetime
{
    private readonly FixedTimeProvider _clock = new();
    private SqliteTestDatabase _database = null!;

    public async ValueTask InitializeAsync()
    {
        _database = await SqliteTestDatabase.CreateAsync();
        await _database.AddCourseAsync("Razor Basics", level: CourseLevel.Beginner, hours: 2);
        await _database.AddCourseAsync("Advanced Razor", level: CourseLevel.Advanced, hours: 9);
        await _database.AddCourseAsync("EF Core Intro", level: CourseLevel.Intermediate, hours: 5);
        await _database.AddCourseAsync("100% Coverage", level: CourseLevel.Advanced, hours: 4);
        await _database.AddCourseAsync("Draft Course", published: false);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    private CourseService CreateService(out Web.Data.AppDbContext db)
    {
        db = _database.CreateContext();
        return new CourseService(db, _clock, NullLogger<CourseService>.Instance);
    }

    [Fact]
    public async Task Search_returns_only_published_courses_by_default()
    {
        var service = CreateService(out var db);
        await using var _ = db;

        var result = await service.SearchAsync(new CourseQuery { PageSize = 50 });

        Assert.Equal(4, result.TotalCount);
        Assert.DoesNotContain(result.Items, c => c.Title == "Draft Course");
    }

    [Fact]
    public async Task Search_can_include_unpublished_courses_for_admins()
    {
        var service = CreateService(out var db);
        await using var _ = db;

        var result = await service.SearchAsync(new CourseQuery { IncludeUnpublished = true, PageSize = 50 });

        Assert.Equal(5, result.TotalCount);
    }

    [Theory]
    [InlineData("razor", 2)]
    [InlineData("RAZOR", 2)] // SQLite LIKE is case-insensitive for ASCII
    [InlineData("100%", 1)] // % is escaped, so it is matched literally
    [InlineData("_", 0)] // so is _
    [InlineData("summary of ef", 1)] // the summary is searched too
    [InlineData("nothing like this", 0)]
    public async Task Search_filters_on_title_and_summary(string term, int expected)
    {
        var service = CreateService(out var db);
        await using var _ = db;

        var result = await service.SearchAsync(new CourseQuery { Search = term });

        Assert.Equal(expected, result.TotalCount);
    }

    [Fact]
    public async Task Search_filters_by_level()
    {
        var service = CreateService(out var db);
        await using var _ = db;

        var result = await service.SearchAsync(new CourseQuery { Level = CourseLevel.Advanced });

        Assert.Equal(["100% Coverage", "Advanced Razor"], result.Items.Select(c => c.Title));
    }

    [Theory]
    [InlineData(CourseSort.Title, "100% Coverage")]
    [InlineData(CourseSort.Shortest, "Razor Basics")]
    [InlineData(CourseSort.Longest, "Advanced Razor")]
    public async Task Search_sorts(CourseSort sort, string expectedFirst)
    {
        var service = CreateService(out var db);
        await using var _ = db;

        var result = await service.SearchAsync(new CourseQuery { Sort = sort });

        Assert.Equal(expectedFirst, result.Items[0].Title);
    }

    [Fact]
    public async Task Search_pages_and_clamps_out_of_range_pages()
    {
        var service = CreateService(out var db);
        await using var _ = db;

        var second = await service.SearchAsync(new CourseQuery { PageSize = 3, Page = 2 });
        var tooFar = await service.SearchAsync(new CourseQuery { PageSize = 3, Page = 99 });

        Assert.Single(second.Items);
        Assert.Equal(2, second.TotalPages);
        Assert.Equal(2, tooFar.Page);
    }

    [Fact]
    public void Generated_sql_uses_like_with_escape_and_paging()
    {
        var service = CreateService(out var db);
        using var _ = db;

        var sql = service.GetSearchSql(new CourseQuery { Search = "razor" });

        Assert.Contains("LIKE", sql);
        Assert.Contains("ESCAPE", sql);
        Assert.Contains("LIMIT", sql);
    }

    [Fact]
    public async Task Create_stores_a_course_with_the_current_time()
    {
        var service = CreateService(out var db);
        await using var _ = db;

        var result = await service.CreateAsync(new CourseInput
        {
            Title = "  Testing 101  ",
            Summary = "How to write good tests.",
            Level = CourseLevel.Intermediate,
            DurationHours = 3,
            IsPublished = true,
        });

        Assert.True(result.Succeeded);
        var saved = await service.FindAsync(result.Id);
        Assert.NotNull(saved);
        Assert.Equal("Testing 101", saved.Title); // trimmed
        Assert.Equal(_clock.Now.UtcDateTime, saved.CreatedAtUtc);
    }

    [Fact]
    public async Task Create_rejects_a_duplicate_title()
    {
        var service = CreateService(out var db);
        await using var _ = db;

        var result = await service.CreateAsync(new CourseInput { Title = "Razor Basics", Summary = "Again and again", Level = CourseLevel.Beginner });

        Assert.Equal(SaveStatus.DuplicateTitle, result.Status);
    }

    [Fact]
    public async Task Update_changes_the_course_and_allows_keeping_its_own_title()
    {
        var course = await _database.AddCourseAsync("Original Title");
        var service = CreateService(out var db);
        await using var _ = db;

        var input = new CourseInput { Title = "Original Title", Summary = "A brand new summary", Level = CourseLevel.Advanced, DurationHours = 12 };
        var result = await service.UpdateAsync(course.Id, input);

        Assert.True(result.Succeeded);
        await using var check = _database.CreateContext();
        var saved = await check.Courses.SingleAsync(c => c.Id == course.Id);
        Assert.Equal("A brand new summary", saved.Summary);
        Assert.Equal(CourseLevel.Advanced, saved.Level);
        Assert.Equal(12, saved.DurationHours);
    }

    [Fact]
    public async Task Update_reports_missing_courses_and_title_clashes()
    {
        var service = CreateService(out var db);
        await using var _ = db;
        var other = await _database.AddCourseAsync("Some Course");

        var missing = await service.UpdateAsync(9999, new CourseInput { Title = "X title", Summary = "Some summary", Level = CourseLevel.Beginner });
        var clash = await service.UpdateAsync(other.Id, new CourseInput { Title = "Razor Basics", Summary = "Some summary", Level = CourseLevel.Beginner });

        Assert.Equal(SaveStatus.NotFound, missing.Status);
        Assert.Equal(SaveStatus.DuplicateTitle, clash.Status);
    }

    [Fact]
    public async Task Delete_removes_the_course_and_its_enrollments()
    {
        var course = await _database.AddCourseAsync("To Be Deleted");
        await _database.AddUserAsync("user-1");
        await using (var setup = _database.CreateContext())
        {
            setup.Enrollments.Add(new Enrollment { CourseId = course.Id, UserId = "user-1", EnrolledAtUtc = DateTime.UtcNow });
            await setup.SaveChangesAsync();
        }

        var service = CreateService(out var db);
        await using var _ = db;

        Assert.True(await service.DeleteAsync(course.Id));
        Assert.False(await service.DeleteAsync(course.Id));

        await using var check = _database.CreateContext();
        Assert.False(await check.Enrollments.AnyAsync(e => e.CourseId == course.Id));
    }
}
