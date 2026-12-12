using Microsoft.EntityFrameworkCore;
using RazorSchool.Web.Data;
using RazorSchool.Web.Diagnostics;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Services.Courses;

/// <summary>
/// All course data access in one place. Pages depend on <see cref="ICourseService"/>,
/// never on EF Core directly, which keeps page models thin and easy to test.
/// </summary>
public sealed partial class CourseService(
    AppDbContext db,
    TimeProvider clock,
    ILogger<CourseService> logger) : ICourseService
{
    public async Task<PagedResult<CourseListItem>> SearchAsync(
        CourseQuery query,
        CancellationToken cancellationToken = default)
    {
        // A custom span: it appears as a child of the HTTP request span in the trace.
        using var activity = Telemetry.ActivitySource.StartActivity("Courses.Search");
        activity?.SetTag("course.search", query.Search);
        activity?.SetTag("course.level", query.Level?.ToString());
        activity?.SetTag("course.sort", query.Sort.ToString());

        var courses = Filter(query);

        // Nothing has run yet: the IQueryable above is only a description of the SQL.
        var total = await courses.CountAsync(cancellationToken);
        var (page, pageSize) = Paging.Normalize(query.Page, query.PageSize, total);

        var items = await ToPage(Sort(courses, query.Sort), page, pageSize).ToListAsync(cancellationToken);
        activity?.SetTag("course.results", total);
        LogSearch(query.Search, total);

        return new PagedResult<CourseListItem>(items, page, pageSize, total);
    }

    public string GetSearchSql(CourseQuery query)
    {
        var (page, pageSize) = Paging.Normalize(query.Page, query.PageSize, totalCount: int.MaxValue);
        return ToPage(Sort(Filter(query), query.Sort), page, pageSize).ToQueryString();
    }

    public Task<Course?> FindAsync(int id, CancellationToken cancellationToken = default) =>
        db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<SaveResult> CreateAsync(CourseInput input, CancellationToken cancellationToken = default)
    {
        if (await TitleExistsAsync(input.Title, exceptId: null, cancellationToken))
        {
            return new SaveResult(SaveStatus.DuplicateTitle);
        }

        var course = new Course
        {
            Title = input.Title.Trim(),
            Summary = input.Summary.Trim(),
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime,
        };
        Apply(input, course);

        db.Courses.Add(course);
        await db.SaveChangesAsync(cancellationToken);

        LogCreated(course.Id, course.Title);
        return new SaveResult(SaveStatus.Saved, course.Id);
    }

    public async Task<SaveResult> UpdateAsync(int id, CourseInput input, CancellationToken cancellationToken = default)
    {
        // Tracked query: EF Core remembers the original values and
        // SaveChanges only updates the columns that actually changed.
        var course = await db.Courses.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null)
        {
            return new SaveResult(SaveStatus.NotFound);
        }

        if (await TitleExistsAsync(input.Title, exceptId: id, cancellationToken))
        {
            return new SaveResult(SaveStatus.DuplicateTitle, id);
        }

        Apply(input, course);
        await db.SaveChangesAsync(cancellationToken);

        LogUpdated(id);
        return new SaveResult(SaveStatus.Saved, id);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        // ExecuteDeleteAsync sends one DELETE statement without loading the entity first.
        // Enrollments go too, thanks to ON DELETE CASCADE in the schema.
        var deleted = await db.Courses.Where(c => c.Id == id).ExecuteDeleteAsync(cancellationToken);
        if (deleted > 0)
        {
            LogDeleted(id);
        }

        return deleted > 0;
    }

    /// <summary>Builds the WHERE part of the search. Each option adds one LINQ operator.</summary>
    private IQueryable<Course> Filter(CourseQuery query)
    {
        // AsNoTracking: we only read, so EF Core does not need to watch for changes.
        var courses = db.Courses.AsNoTracking();

        if (!query.IncludeUnpublished)
        {
            courses = courses.Where(c => c.IsPublished);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = LikePattern.Contains(query.Search.Trim());
            courses = courses.Where(c =>
                EF.Functions.Like(c.Title, pattern, LikePattern.EscapeCharacter) ||
                EF.Functions.Like(c.Summary, pattern, LikePattern.EscapeCharacter));
        }

        if (query.Level is { } level)
        {
            courses = courses.Where(c => c.Level == level);
        }

        return courses;
    }

    /// <summary>Paging and a projection to the list DTO: only the needed columns are read.</summary>
    private static IQueryable<CourseListItem> ToPage(IQueryable<Course> courses, int page, int pageSize) =>
        courses
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CourseListItem(
                c.Id,
                c.Title,
                c.Summary,
                c.Level,
                c.DurationHours,
                c.IsPublished,
                c.CreatedAtUtc,
                c.Enrollments.Count));

    private Task<bool> TitleExistsAsync(string title, int? exceptId, CancellationToken cancellationToken)
    {
        var trimmed = title.Trim();
        return db.Courses.AnyAsync(c => c.Title == trimmed && c.Id != exceptId, cancellationToken);
    }

    private static void Apply(CourseInput input, Course course)
    {
        course.Title = input.Title.Trim();
        course.Summary = input.Summary.Trim();
        course.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        course.Level = input.Level ?? CourseLevel.Beginner;
        course.DurationHours = input.DurationHours;
        course.IsPublished = input.IsPublished;
    }

    private static IQueryable<Course> Sort(IQueryable<Course> courses, CourseSort sort) => sort switch
    {
        CourseSort.Newest => courses.OrderByDescending(c => c.CreatedAtUtc).ThenBy(c => c.Id),
        CourseSort.Shortest => courses.OrderBy(c => c.DurationHours).ThenBy(c => c.Title),
        CourseSort.Longest => courses.OrderByDescending(c => c.DurationHours).ThenBy(c => c.Title),
        _ => courses.OrderBy(c => c.Title).ThenBy(c => c.Id),
    };

    [LoggerMessage(Level = LogLevel.Debug, Message = "Course search for '{Search}' returned {Count} courses")]
    private partial void LogSearch(string? search, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Course {CourseId} '{Title}' created")]
    private partial void LogCreated(int courseId, string title);

    [LoggerMessage(Level = LogLevel.Information, Message = "Course {CourseId} updated")]
    private partial void LogUpdated(int courseId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Course {CourseId} deleted")]
    private partial void LogDeleted(int courseId);
}
