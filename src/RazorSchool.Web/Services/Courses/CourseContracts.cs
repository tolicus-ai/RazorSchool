using System.ComponentModel.DataAnnotations;
using RazorSchool.Web.Data;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Services.Courses;

/// <summary>Everything the catalog page can ask for. Bound straight from the query string.</summary>
public sealed record CourseQuery
{
    public string? Search { get; init; }

    public CourseLevel? Level { get; init; }

    public CourseSort Sort { get; init; } = CourseSort.Title;

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = Paging.DefaultPageSize;

    /// <summary>Administrators also see draft courses.</summary>
    public bool IncludeUnpublished { get; init; }
}

public enum CourseSort
{
    [Display(Name = "Title (A-Z)")]
    Title,

    [Display(Name = "Newest first")]
    Newest,

    [Display(Name = "Shortest first")]
    Shortest,

    [Display(Name = "Longest first")]
    Longest,
}

/// <summary>A read-only projection: lists only load the columns they show.</summary>
public sealed record CourseListItem(
    int Id,
    string Title,
    string Summary,
    CourseLevel Level,
    int DurationHours,
    bool IsPublished,
    DateTime CreatedAtUtc,
    int EnrollmentCount);

/// <summary>
/// The form model used by the admin Create and Edit pages. Validation lives here,
/// at the boundary, so the entity stays a plain persistence class.
/// </summary>
public sealed class CourseInput
{
    [Required]
    [StringLength(Limits.CourseTitle, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(Limits.CourseSummary, MinimumLength = 10)]
    public string Summary { get; set; } = string.Empty;

    [StringLength(Limits.CourseDescription)]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [Required]
    public CourseLevel? Level { get; set; }

    [Display(Name = "Duration (hours)")]
    [Range(1, 200)]
    public int DurationHours { get; set; } = 1;

    [Display(Name = "Published (visible in the public catalog)")]
    public bool IsPublished { get; set; }

    public static CourseInput FromEntity(Course course) => new()
    {
        Title = course.Title,
        Summary = course.Summary,
        Description = course.Description,
        Level = course.Level,
        DurationHours = course.DurationHours,
        IsPublished = course.IsPublished,
    };
}

public enum SaveStatus
{
    Saved,
    NotFound,
    DuplicateTitle,
}

public sealed record SaveResult(SaveStatus Status, int Id = 0)
{
    public bool Succeeded => Status == SaveStatus.Saved;
}

public interface ICourseService
{
    Task<PagedResult<CourseListItem>> SearchAsync(CourseQuery query, CancellationToken cancellationToken = default);

    /// <summary>The SQL statement EF Core generates for one page of <see cref="SearchAsync"/> (for teaching).</summary>
    string GetSearchSql(CourseQuery query);

    Task<Course?> FindAsync(int id, CancellationToken cancellationToken = default);

    Task<SaveResult> CreateAsync(CourseInput input, CancellationToken cancellationToken = default);

    Task<SaveResult> UpdateAsync(int id, CourseInput input, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
