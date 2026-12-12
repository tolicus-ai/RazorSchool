namespace RazorSchool.Web.Models;

/// <summary>Links a user to a course they joined (a many-to-many with a payload).</summary>
public sealed class Enrollment
{
    public int Id { get; set; }

    public int CourseId { get; set; }

    public Course? Course { get; set; }

    public required string UserId { get; set; }

    public ApplicationUser? User { get; set; }

    public DateTime EnrolledAtUtc { get; set; }
}
