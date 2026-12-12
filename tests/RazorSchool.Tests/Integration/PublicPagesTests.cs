using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using RazorSchool.Tests.Infrastructure;
using RazorSchool.TestSupport;
using RazorSchool.Web.Lessons;

namespace RazorSchool.Tests.Integration;

/// <summary>Every public screen renders for an anonymous visitor, with its lesson banner and source blocks.</summary>
public sealed class PublicPagesTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    public static TheoryData<string> PublicLessonPages =>
        new(LessonCatalog.All.Where(l => l.Access == LessonAccess.Public).Select(l => l.PagePath));

    [Theory]
    [MemberData(nameof(PublicLessonPages))]
    public async Task Every_public_lesson_renders(string page)
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(page);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var lesson = LessonCatalog.FindByPage(page)!;
        Assert.Contains($"Lesson {lesson.Number} of {LessonCatalog.All.Count}", html);
        Assert.Contains("<h1", html);
        Assert.DoesNotContain("class=\"alert alert-warning\">Source file not found", html);
    }

    [Fact]
    public async Task Home_page_and_menu_list_every_lesson()
    {
        var html = await factory.CreateClient().GetStringAsync("/");

        Assert.Equal(LessonCatalog.All.Count, html.CountOccurrences("data-testid=\"lesson-card\""));
        Assert.Equal(LessonCatalog.All.Count, html.CountOccurrences("class=\"dropdown-item\""));
        Assert.Contains("data-testid=\"site-stats\"", html); // the view component rendered
    }

    [Fact]
    public async Task Every_page_shows_its_trace_id() =>
        Assert.Matches(new Regex("data-testid=\"trace-id\">[0-9a-f]{32}<"), await factory.CreateClient().GetStringAsync("/Forms/Contact"));

    [Theory]
    [InlineData("/lib/bootstrap/dist/css/bootstrap.min.css", "text/css")] // restored by LibMan
    [InlineData("/lib/jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.min.js", "text/javascript")]
    [InlineData("/lib/highlightjs/highlight.min.js", "text/javascript")]
    [InlineData("/css/site.css", "text/css")]
    [InlineData("/js/dynamic.js", "text/javascript")]
    public async Task Static_files_are_served(string path, string contentType)
    {
        var response = await factory.CreateClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Fingerprinted_asset_urls_in_the_layout_are_served()
    {
        // The layout's <script>/<link> URLs contain a content hash (MapStaticAssets + WithStaticAssets).
        var client = factory.CreateClient();
        var html = await client.GetStringAsync("/");
        var urls = Regex.Matches(html, "(?:src|href)=\"(?<url>/(?:lib|css|js)/[^\"]+)\"").Select(m => m.Groups["url"].Value).ToList();

        Assert.NotEmpty(urls);
        foreach (var url in urls)
        {
            var response = await client.GetAsync(url);
            Assert.True(response.IsSuccessStatusCode, url);
            Assert.NotEmpty(await response.Content.ReadAsByteArrayAsync());
        }
    }

    [Theory]
    [InlineData("/this/page/does/not/exist")]
    [InlineData("/Courses/Details/abc")] // fails the {id:int} constraint
    [InlineData("/Courses/Details/99999")] // NotFound() from the handler
    public async Task Unknown_pages_get_the_friendly_404_page(string path)
    {
        var response = await factory.CreateClient().GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("data-testid=\"status-code\">404<", html);
    }

    [Fact]
    public async Task Draft_courses_are_hidden_from_visitors()
    {
        var draftId = await factory.WithDbAsync(db => db.Courses.Where(c => !c.IsPublished).Select(c => c.Id).FirstAsync());

        var response = await factory.CreateClient().GetAsync($"/Courses/Details/{draftId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Course_details_show_the_course()
    {
        var course = await factory.WithDbAsync(db => db.Courses.FirstAsync(c => c.IsPublished));

        var html = await factory.CreateClient().GetStringAsync($"/Courses/Details/{course.Id}");

        Assert.Contains($"data-testid=\"course-title\">{course.Title}<", html);
        Assert.Contains("data-testid=\"enroll-button\"", html);
    }

    [Fact]
    public async Task Login_page_does_not_reveal_demo_accounts_outside_development()
    {
        var html = await factory.CreateClient().GetStringAsync("/Account/Login");

        Assert.DoesNotContain("data-testid=\"demo-accounts\"", html);
        Assert.DoesNotContain(TestAccounts.Admin.Password, html);
    }

    [Fact]
    public async Task Startup_lesson_shows_the_environment_and_migrations()
    {
        var html = await factory.CreateClient().GetStringAsync("/Basics/Startup");

        Assert.Contains($"data-testid=\"environment\">{RazorSchoolFactory.EnvironmentName}<", html);
        Assert.Contains("InitialCreate", html);
    }

    [Fact]
    public async Task Razor_syntax_lesson_encodes_untrusted_input()
    {
        var html = await factory.CreateClient().GetStringAsync("/Basics/RazorSyntax");

        Assert.Contains("Encoded (safe): &lt;script&gt;", html);
        Assert.DoesNotContain("<script>alert(", html);
    }
}

public sealed class ErrorHandlingTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    [Fact]
    public async Task An_exception_shows_the_error_page_with_a_trace_id()
    {
        var client = factory.CreateNonRedirectingClient();

        var response = await client.PostFormAsync("/Basics/Errors", new Dictionary<string, string>(), "/Basics/Errors?handler=Throw");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("Something went wrong", html);
        Assert.Matches(new Regex("data-testid=\"error-trace-id\">[0-9a-f]{32}<"), html);
        Assert.DoesNotContain("InvalidOperationException", html); // no details leak to the user
    }

    [Fact]
    public async Task Status_codes_without_a_body_get_a_status_page()
    {
        var response = await factory.CreateClient().GetAsync("/Basics/Errors?handler=Status&code=418");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal((HttpStatusCode)418, response.StatusCode);
        Assert.Contains("teapot", html);
    }
}
