namespace RazorSchool.Web.Models;

/// <summary>
/// A course in the school catalog. Entities are plain classes: EF Core maps them
/// to tables using the conventions plus the rules in <c>Data/Configurations</c>.
/// </summary>
public sealed class Course
{
    public int Id { get; set; }

    public required string Title { get; set; }

    /// <summary>One or two sentences shown in lists.</summary>
    public required string Summary { get; set; }

    /// <summary>Optional long description shown on the details page.</summary>
    public string? Description { get; set; }

    public CourseLevel Level { get; set; }

    public int DurationHours { get; set; }

    /// <summary>Unpublished courses are only visible to administrators.</summary>
    public bool IsPublished { get; set; }

    /// <summary>Stored in UTC. SQLite has no date type, EF Core stores it as ISO-8601 text.</summary>
    public DateTime CreatedAtUtc { get; set; }

    public ICollection<Enrollment> Enrollments { get; } = [];
}
