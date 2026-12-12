using RazorSchool.Web.Models;

namespace RazorSchool.Web.Data;

/// <summary>The demo catalog. Enough rows to make searching, sorting and paging interesting.</summary>
public static class SampleCourses
{
    public static List<Course> Create(DateTime nowUtc)
    {
        var rows = new (string Title, string Summary, CourseLevel Level, int Hours, bool Published)[]
        {
            ("Razor Pages Fundamentals", "Pages, page models, handlers and the request pipeline.", CourseLevel.Beginner, 6, true),
            ("Razor Syntax in Depth", "Expressions, code blocks, loops, encoding and templated delegates.", CourseLevel.Beginner, 4, true),
            ("Forms and Validation", "Model binding, data annotations, client-side validation and the PRG pattern.", CourseLevel.Beginner, 5, true),
            ("Layouts, Partials and View Components", "Reusing markup without copy and paste.", CourseLevel.Beginner, 3, true),
            ("Tag Helpers from Scratch", "Use the built-in tag helpers and write your own.", CourseLevel.Intermediate, 4, true),
            ("EF Core with SQLite", "DbContext, migrations, LINQ queries and change tracking.", CourseLevel.Intermediate, 8, true),
            ("Dependency Injection Explained", "Service lifetimes, keyed services and the options pattern.", CourseLevel.Intermediate, 3, true),
            ("Authentication with Identity", "Register, sign in, cookies and password hashing.", CourseLevel.Intermediate, 6, true),
            ("Authorization Policies", "Roles, claims, policies and resource-based checks.", CourseLevel.Advanced, 5, true),
            ("Secure File Uploads", "Size limits, allow-lists, file signatures and safe storage.", CourseLevel.Advanced, 3, true),
            ("Observability with OpenTelemetry", "Structured logging, traces and spans you can follow.", CourseLevel.Advanced, 4, true),
            ("Dynamic Pages with fetch()", "Partial updates, JSON handlers and anti-forgery tokens.", CourseLevel.Intermediate, 3, true),
            ("Testing Razor Pages", "Unit tests, WebApplicationFactory and Playwright browser tests.", CourseLevel.Advanced, 7, true),
            ("Deploying ASP.NET Core", "Publishing, configuration per environment and health checks.", CourseLevel.Advanced, 4, false),
        };

        return rows
            .Select((row, index) => new Course
            {
                Title = row.Title,
                Summary = row.Summary,
                Description = $"{row.Summary} This course is part of the RazorSchool sample catalog.",
                Level = row.Level,
                DurationHours = row.Hours,
                IsPublished = row.Published,
                // Spread creation dates so "newest first" sorting has something to show.
                CreatedAtUtc = nowUtc.AddDays(-(rows.Length - index)),
            })
            .ToList();
    }
}
