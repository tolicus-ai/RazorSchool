using Microsoft.EntityFrameworkCore;
using RazorSchool.Web.Data;

namespace RazorSchool.Web.Services.Stats;

public sealed record SiteStats(int PublishedCourses, int Members, int Enrollments, int Files, DateTime GeneratedAtUtc);

public interface ISiteStatsService
{
    Task<SiteStats> GetAsync(CancellationToken cancellationToken = default);
}

/// <summary>Live numbers for the stats view component and the JSON endpoint on the Dynamic page.</summary>
public sealed class SiteStatsService(AppDbContext db, TimeProvider clock) : ISiteStatsService
{
    public async Task<SiteStats> GetAsync(CancellationToken cancellationToken = default)
    {
        // A DbContext is not thread-safe, so these queries run one after another, not with Task.WhenAll.
        var courses = await db.Courses.CountAsync(c => c.IsPublished, cancellationToken);
        var members = await db.Users.CountAsync(cancellationToken);
        var enrollments = await db.Enrollments.CountAsync(cancellationToken);
        var files = await db.StoredFiles.CountAsync(cancellationToken);

        return new SiteStats(courses, members, enrollments, files, clock.GetUtcNow().UtcDateTime);
    }
}
