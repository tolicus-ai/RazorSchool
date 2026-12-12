using Microsoft.EntityFrameworkCore;
using RazorSchool.Web.Data;
using RazorSchool.Web.Diagnostics;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Services.Enrollments;

public enum EnrollmentResult
{
    Enrolled,
    AlreadyEnrolled,
    CourseNotFound,
}

public sealed record MyCourse(int CourseId, string Title, CourseLevel Level, int DurationHours, DateTime EnrolledAtUtc);

public interface IEnrollmentService
{
    Task<EnrollmentResult> EnrollAsync(int courseId, string userId, CancellationToken cancellationToken = default);

    Task<bool> UnenrollAsync(int courseId, string userId, CancellationToken cancellationToken = default);

    Task<bool> IsEnrolledAsync(int courseId, string userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MyCourse>> ListForUserAsync(string userId, CancellationToken cancellationToken = default);
}

public sealed partial class EnrollmentService(
    AppDbContext db,
    TimeProvider clock,
    ILogger<EnrollmentService> logger) : IEnrollmentService
{
    public async Task<EnrollmentResult> EnrollAsync(int courseId, string userId, CancellationToken cancellationToken = default)
    {
        using var activity = Telemetry.ActivitySource.StartActivity("Enrollments.Enroll");
        activity?.SetTag("course.id", courseId);

        var courseIsOpen = await db.Courses.AnyAsync(c => c.Id == courseId && c.IsPublished, cancellationToken);
        if (!courseIsOpen)
        {
            return EnrollmentResult.CourseNotFound;
        }

        if (await IsEnrolledAsync(courseId, userId, cancellationToken))
        {
            return EnrollmentResult.AlreadyEnrolled;
        }

        db.Enrollments.Add(new Enrollment
        {
            CourseId = courseId,
            UserId = userId,
            EnrolledAtUtc = clock.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync(cancellationToken);

        LogEnrolled(userId, courseId);
        return EnrollmentResult.Enrolled;
    }

    public async Task<bool> UnenrollAsync(int courseId, string userId, CancellationToken cancellationToken = default)
    {
        var removed = await db.Enrollments
            .Where(e => e.CourseId == courseId && e.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
        return removed > 0;
    }

    public Task<bool> IsEnrolledAsync(int courseId, string userId, CancellationToken cancellationToken = default) =>
        db.Enrollments.AnyAsync(e => e.CourseId == courseId && e.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<MyCourse>> ListForUserAsync(string userId, CancellationToken cancellationToken = default) =>
        await db.Enrollments
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.EnrolledAtUtc)
            .Select(e => new MyCourse(e.CourseId, e.Course!.Title, e.Course.Level, e.Course.DurationHours, e.EnrolledAtUtc))
            .ToListAsync(cancellationToken);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} enrolled in course {CourseId}")]
    private partial void LogEnrolled(string userId, int courseId);
}
