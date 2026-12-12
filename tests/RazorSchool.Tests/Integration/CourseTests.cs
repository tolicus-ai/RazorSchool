using System.Net;
using Microsoft.EntityFrameworkCore;
using RazorSchool.Tests.Infrastructure;
using RazorSchool.TestSupport;
using RazorSchool.Web.Data;
using RazorSchool.Web.Models;

namespace RazorSchool.Tests.Integration;

public sealed class CourseCatalogTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    private static readonly List<Course> Published = SampleCourses.Create(DateTime.UtcNow).Where(c => c.IsPublished).ToList();

    private static string Summary(int first, int last, int total) => $"Showing {first}-{last} of {total} courses.";

    [Fact]
    public async Task First_page_shows_six_published_courses()
    {
        var html = await factory.CreateClient().GetStringAsync("/Courses");

        Assert.Contains(Summary(1, 6, Published.Count), html);
        Assert.Equal(6, html.CountOccurrences("data-testid=\"course-card\""));
        Assert.Contains("LIMIT", html); // the generated SQL is shown
    }

    [Fact]
    public async Task Search_matches_title_and_summary_case_insensitively()
    {
        var expected = Published.Count(c =>
            c.Title.Contains("razor", StringComparison.OrdinalIgnoreCase) ||
            c.Summary.Contains("razor", StringComparison.OrdinalIgnoreCase));

        var html = await factory.CreateClient().GetStringAsync("/Courses?Search=RaZoR");

        Assert.Contains(Summary(1, expected, expected), html);
    }

    [Fact]
    public async Task Level_filter_and_sorting_work_together()
    {
        var advanced = Published.Where(c => c.Level == CourseLevel.Advanced).OrderByDescending(c => c.DurationHours).ThenBy(c => c.Title).ToList();

        var html = await factory.CreateClient().GetStringAsync("/Courses?Level=Advanced&Sort=Longest");

        Assert.Contains(Summary(1, Math.Min(6, advanced.Count), advanced.Count), html);
        Assert.True(html.IndexOf(advanced[0].Title, StringComparison.Ordinal) < html.IndexOf(advanced[1].Title, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(99)] // clamped to the last page
    public async Task Last_page_holds_the_rest(int pageNumber)
    {
        var html = await factory.CreateClient().GetStringAsync($"/Courses?pageNumber={pageNumber}");

        Assert.Contains(Summary(13, Published.Count, Published.Count), html);
    }

    [Fact]
    public async Task Admins_also_see_drafts()
    {
        var admin = await factory.CreateSignedInClientAsync(TestAccounts.Admin);

        var html = await admin.GetStringAsync("/Courses?pageNumber=3");

        Assert.Contains($"of {Published.Count + 1} courses.", html);
        Assert.Contains("Admin: draft courses included", html);
    }
}

public sealed class EnrollmentTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    private Task<int> CourseIdAsync(int skip) =>
        factory.WithDbAsync(db => db.Courses.Where(c => c.IsPublished).OrderBy(c => c.Id).Skip(skip).Select(c => c.Id).FirstAsync());

    [Fact]
    public async Task Anonymous_users_must_sign_in_to_enroll_and_come_back_to_the_course()
    {
        var id = await CourseIdAsync(0);
        var client = factory.CreateNonRedirectingClient();

        var response = await client.PostFormAsync($"/Courses/Details/{id}", new Dictionary<string, string>(), $"/Courses/Details/{id}?handler=Enroll");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/Account/Login?ReturnUrl={Uri.EscapeDataString($"/Courses/Details/{id}")}", response.RedirectPath());
    }

    [Fact]
    public async Task Members_enroll_see_the_course_in_my_courses_and_can_leave()
    {
        var id = await CourseIdAsync(1);
        var client = await factory.CreateSignedInClientAsync(TestAccounts.Member);

        var enroll = await client.PostFormAsync($"/Courses/Details/{id}", new Dictionary<string, string>(), $"/Courses/Details/{id}?handler=Enroll");
        var details = await client.FollowRedirectAsync(enroll);
        var myCourses = await client.GetStringAsync("/Members/MyCourses");

        Assert.Contains("data-testid=\"enrolled-badge\"", details);
        Assert.Contains($"href=\"/Courses/Details/{id}\"", myCourses);

        var again = await client.PostFormAsync($"/Courses/Details/{id}", new Dictionary<string, string>(), $"/Courses/Details/{id}?handler=Enroll");
        Assert.Contains("You are already enrolled", await client.FollowRedirectAsync(again));

        var leave = await client.PostFormAsync("/Members/MyCourses", new Dictionary<string, string>(), $"/Members/MyCourses?handler=Leave&courseId={id}");
        Assert.DoesNotContain($"href=\"/Courses/Details/{id}\"", await client.FollowRedirectAsync(leave));
    }
}

public sealed class AdminCourseTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    private static Dictionary<string, string> CourseForm(string title, string published = "true") => new()
    {
        ["Input.Title"] = title,
        ["Input.Summary"] = "A course created by an automated test.",
        ["Input.Description"] = "Line one\nLine two",
        ["Input.Level"] = "2",
        ["Input.DurationHours"] = "4",
        ["Input.IsPublished"] = published,
    };

    private Task<Course?> FindAsync(string title) =>
        factory.WithDbAsync(db => db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Title == title));

    [Fact]
    public async Task Create_edit_and_delete_a_course()
    {
        var admin = await factory.CreateSignedInClientAsync(TestAccounts.Admin);
        var title = $"Created {Guid.NewGuid():N}"[..20];

        // Create
        var created = await admin.PostFormAsync("/Admin/Courses/Create", CourseForm(title));
        Assert.Equal("/Admin/Courses", created.RedirectPath());
        Assert.Contains($"Course &#x27;{title}&#x27; was created.", await admin.FollowRedirectAsync(created));
        var course = await FindAsync(title);
        Assert.NotNull(course);
        Assert.Equal(CourseLevel.Intermediate, course.Level);

        // It is now in the public catalog
        Assert.Contains(title, await factory.CreateClient().GetStringAsync($"/Courses?Search={title}"));

        // Edit
        var editPage = await admin.GetStringAsync($"/Admin/Courses/Edit/{course.Id}");
        Assert.Contains($"value=\"{title}\"", editPage);
        var newTitle = title + " v2";
        var edited = await admin.PostFormAsync($"/Admin/Courses/Edit/{course.Id}", CourseForm(newTitle, published: "false"));
        Assert.Equal("/Admin/Courses", edited.RedirectPath());
        var saved = await FindAsync(newTitle);
        Assert.NotNull(saved);
        Assert.False(saved.IsPublished);

        // Delete
        Assert.Contains(newTitle, await admin.GetStringAsync($"/Admin/Courses/Delete/{course.Id}"));
        var deleted = await admin.PostFormAsync($"/Admin/Courses/Delete/{course.Id}", new Dictionary<string, string>());
        Assert.Equal("/Admin/Courses", deleted.RedirectPath());
        Assert.Null(await FindAsync(newTitle));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/Courses/Details/{course.Id}")).StatusCode);
    }

    [Fact]
    public async Task Invalid_and_duplicate_courses_are_rejected()
    {
        var admin = await factory.CreateSignedInClientAsync(TestAccounts.Admin);
        var existing = SampleCourses.Create(DateTime.UtcNow)[0].Title;

        var empty = await (await admin.PostFormAsync("/Admin/Courses/Create", new Dictionary<string, string>())).Content.ReadAsStringAsync();
        var duplicate = await (await admin.PostFormAsync("/Admin/Courses/Create", CourseForm(existing))).Content.ReadAsStringAsync();

        Assert.Contains("The Title field is required.", empty);
        Assert.Contains("The Level field is required.", empty);
        Assert.Contains("A course with this title already exists.", duplicate);
    }

    [Fact]
    public async Task Editing_a_missing_course_is_a_404()
    {
        var admin = await factory.CreateSignedInClientAsync(TestAccounts.Admin);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/Admin/Courses/Edit/987654")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/Admin/Courses/Delete/987654")).StatusCode);
    }

    [Fact]
    public async Task Admins_read_contact_messages()
    {
        var subject = $"For the admin {Guid.NewGuid():N}";
        await factory.CreateClient().PostFormAsync("/Forms/Contact", new Dictionary<string, string>
        {
            ["Input.Name"] = "Visitor",
            ["Input.Email"] = "visitor@example.com",
            ["Input.Topic"] = "2",
            ["Input.Subject"] = subject,
            ["Input.Message"] = "<script>alert('x')</script> is just text here.",
        });
        var admin = await factory.CreateSignedInClientAsync(TestAccounts.Admin);

        var html = await admin.GetStringAsync("/Admin/Messages");

        Assert.Contains(subject, html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.DoesNotContain("<script>alert(", html);
    }
}
