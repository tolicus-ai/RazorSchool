using Microsoft.EntityFrameworkCore;
using RazorSchool.Tests.Infrastructure;
using RazorSchool.Web.Data;
using RazorSchool.Web.Models;

namespace RazorSchool.Tests.Unit;

public sealed class DataModelTests
{
    [Fact]
    public async Task The_migrations_match_the_model()
    {
        // Fails when someone changes an entity but forgets "dotnet ef migrations add".
        await using var database = await SqliteTestDatabase.CreateAsync();
        await using var db = database.CreateContext();

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task A_user_cannot_enroll_twice_in_the_same_course()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await database.AddUserAsync("u1");
        var course = await database.AddCourseAsync("Course");
        await using var db = database.CreateContext();

        db.Enrollments.Add(new Enrollment { CourseId = course.Id, UserId = "u1" });
        db.Enrollments.Add(new Enrollment { CourseId = course.Id, UserId = "u1" });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Course_levels_are_stored_as_text()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await database.AddCourseAsync("Course", level: CourseLevel.Advanced);
        await using var db = database.CreateContext();

        var stored = await db.Database.SqlQueryRaw<string>("SELECT Level AS Value FROM Courses").SingleAsync();

        Assert.Equal("Advanced", stored);
    }

    [Fact]
    public void Sample_catalog_has_unique_titles_and_one_draft()
    {
        var courses = SampleCourses.Create(DateTime.UtcNow);

        Assert.Equal(courses.Count, courses.Select(c => c.Title).Distinct().Count());
        Assert.Single(courses, c => !c.IsPublished);
        Assert.All(courses, c => Assert.True(c.Title.Length <= Limits.CourseTitle));
    }
}
