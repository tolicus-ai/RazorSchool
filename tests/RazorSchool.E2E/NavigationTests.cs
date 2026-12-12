using System.Text.RegularExpressions;
using RazorSchool.E2E.Infrastructure;
using RazorSchool.TestSupport;
using RazorSchool.Web.Lessons;

namespace RazorSchool.E2E;

public sealed class NavigationTests(AppFixture app) : BrowserTest(app)
{
    [Fact]
    public async Task Home_page_lists_every_lesson_and_starts_lesson_one()
    {
        await Page.GotoAsync("/");

        await Expect(Page.GetByTestId("lesson-card")).ToHaveCountAsync(LessonCatalog.All.Count);
        await Page.GetByRole(AriaRole.Link, new() { Name = "Start with lesson 1" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/Basics/Startup$"));
        await Expect(Page.GetByTestId("lesson-header")).ToContainTextAsync($"Lesson 1 of {LessonCatalog.All.Count}");
        Assert.Empty(JavaScriptErrors);
    }

    [Fact]
    public async Task An_admin_can_walk_through_every_lesson_with_the_pager()
    {
        await SignInAsync(TestAccounts.Admin);
        await Page.GotoAsync(LessonCatalog.All[0].PagePath);

        foreach (var lesson in LessonCatalog.All)
        {
            await Expect(Page.GetByTestId("lesson-header")).ToContainTextAsync($"Lesson {lesson.Number} of {LessonCatalog.All.Count}");
            await Expect(Page.Locator("h1").First).ToBeVisibleAsync();

            if (LessonCatalog.Next(lesson) is not null)
            {
                await Page.GetByTestId("lesson-next").ClickAsync();
            }
        }

        await Expect(Page.GetByTestId("lesson-next")).ToHaveCountAsync(0); // the last lesson has no "next"
        Assert.Empty(JavaScriptErrors);
    }

    [Fact]
    public async Task The_menu_dropdowns_navigate_to_lessons()
    {
        await Page.GotoAsync("/");
        var nav = Page.Locator("#mainNav");

        await nav.GetByRole(AriaRole.Button, new() { Name = LessonCatalog.Fundamentals }).ClickAsync();
        await nav.Locator(".dropdown-menu.show").GetByRole(AriaRole.Link, new() { Name = "Razor syntax" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/Basics/RazorSyntax$"));
        await Expect(Page.GetByTestId("demo-encoding")).ToContainTextAsync("<script>alert('gotcha')</script>"); // shown as text
    }

    [Fact]
    public async Task Source_blocks_are_highlighted_and_expand_on_click()
    {
        await Page.GotoAsync("/Basics/Startup");

        var program = Page.Locator("details.source-view", new() { HasText = "Program.cs" }).First;
        await Expect(program.Locator("code.language-csharp")).ToHaveClassAsync(new Regex("hljs")); // highlight.js ran
        await Expect(program.Locator("pre")).ToContainTextAsync("WebApplication.CreateBuilder");

        var registration = Page.Locator("details.source-view", new() { HasText = "Infrastructure/ServiceRegistration.cs" });
        await Expect(registration.Locator("pre")).Not.ToBeVisibleAsync();
        await registration.Locator("summary").ClickAsync();
        await Expect(registration.Locator("pre")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Tag_helper_lesson_shows_the_generated_html()
    {
        await Page.GotoAsync("/Basics/TagHelpers");

        await Expect(Page.Locator("[data-show-html='#demo-anchor']")).ToContainTextAsync("href=\"/Courses/Details/1\"");
        await Expect(Page.Locator("[data-show-html='#demo-form']")).ToContainTextAsync("__RequestVerificationToken");
        await Expect(Page.GetByTestId("level-badges").Locator(".badge")).ToHaveTextAsync(["Beginner", "Intermediate", "Advanced"]);
    }

    [Fact]
    public async Task Layout_lesson_renders_the_aside_section_and_partials()
    {
        await Page.GotoAsync("/Basics/Layouts");

        await Expect(Page.GetByTestId("aside-section")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("featured-courses").GetByTestId("course-card")).ToHaveCountAsync(3);
    }

    [Fact]
    public async Task Error_pages_are_friendly()
    {
        await Page.GotoAsync("/Basics/Errors");
        await Page.GetByTestId("link-404").ClickAsync();
        await Expect(Page.GetByTestId("status-code")).ToHaveTextAsync("404");

        await Page.GotoAsync("/Basics/Errors");
        await Page.GetByTestId("throw-button").ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Something went wrong" })).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("error-trace-id")).ToHaveTextAsync(new Regex("^[0-9a-f]{32}$"));
    }
}
