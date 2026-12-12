using System.Text.RegularExpressions;
using RazorSchool.E2E.Infrastructure;
using RazorSchool.TestSupport;

namespace RazorSchool.E2E;

public sealed class CourseTests(AppFixture app) : BrowserTest(app)
{
    [Fact]
    public async Task The_catalog_searches_and_pages()
    {
        await Page.GotoAsync("/Courses");
        await Expect(Page.GetByTestId("course-card")).ToHaveCountAsync(6);

        await Page.GetByRole(AriaRole.Link, new() { Name = "2", Exact = true }).ClickAsync();
        await Expect(Page.GetByTestId("result-summary")).ToContainTextAsync("Showing 7-12");

        await Page.GetByLabel("Search title or summary").FillAsync("testing");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Apply" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("Search=testing"));
        await Expect(Page.GetByTestId("course-card")).ToHaveCountAsync(1);
        await Expect(Page.GetByTestId("course-card")).ToContainTextAsync("Testing Razor Pages");
    }

    [Fact]
    public async Task The_generated_sql_can_be_inspected()
    {
        await Page.GotoAsync("/Courses?Level=Advanced");

        await Page.GetByTestId("generated-sql").Locator("summary").ClickAsync();

        await Expect(Page.GetByTestId("generated-sql").Locator("pre")).ToContainTextAsync("FROM \"Courses\"");
    }

    [Fact]
    public async Task A_visitor_signs_in_to_enroll_and_finds_the_course_under_my_courses()
    {
        var account = await RegisterNewMemberAsync("Enrolling Student");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Sign out" }).ClickAsync();

        await Page.GotoAsync("/Courses?Search=Secure");
        await Page.GetByRole(AriaRole.Link, new() { Name = "Secure File Uploads" }).ClickAsync();
        await Page.GetByTestId("enroll-button").ClickAsync();

        // Anonymous: Challenge() sent us to the sign-in page, which returns to the course afterwards.
        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login"));
        await FillSignInFormAsync(account);
        await Expect(Page.GetByTestId("course-title")).ToHaveTextAsync("Secure File Uploads");

        await Page.GetByTestId("enroll-button").ClickAsync();
        await Expect(Page.GetByTestId("enrolled-badge")).ToBeVisibleAsync();

        await Page.GotoAsync("/Members/MyCourses");
        await Expect(Page.GetByTestId("my-courses")).ToContainTextAsync("Secure File Uploads");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Leave" }).ClickAsync();
        await Expect(Page.GetByTestId("no-courses")).ToBeVisibleAsync();
    }
}

public sealed class AdminTests(AppFixture app) : BrowserTest(app)
{
    [Fact]
    public async Task An_admin_creates_edits_and_deletes_a_course()
    {
        var title = $"E2E Course {Guid.NewGuid():N}"[..20];
        await SignInAsync(TestAccounts.Admin);
        await Page.GotoAsync("/Admin/Courses");

        // Create (client-side validation first)
        await Page.GetByTestId("create-course").ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Create course" }).ClickAsync();
        await Expect(Page.GetByTestId("course-form").GetByText("The Title field is required.")).ToBeVisibleAsync();

        await Page.GetByLabel("Title").FillAsync(title);
        await Page.GetByLabel("Level").SelectOptionAsync(new SelectOptionValue { Label = "Advanced" });
        await Page.GetByLabel("Summary").FillAsync("Created by a Playwright test.");
        await Page.GetByLabel("Duration (hours)").FillAsync("6");
        await Page.GetByLabel("Published (visible in the public catalog)").CheckAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Create course" }).ClickAsync();

        await Expect(Page.GetByTestId("status-message")).ToContainTextAsync($"Course '{title}' was created.");
        await Expect(Page.GetByTestId("admin-course-table")).ToContainTextAsync(title);

        // Edit
        await Page.GetByRole(AriaRole.Link, new() { Name = $"Edit {title}" }).ClickAsync();
        await Expect(Page.GetByLabel("Title")).ToHaveValueAsync(title);
        await Page.GetByLabel("Summary").FillAsync("Edited by a Playwright test.");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();
        await Expect(Page.GetByTestId("status-message")).ToContainTextAsync("was saved");

        // The public catalog shows the change
        await Page.GotoAsync($"/Courses?Search={Uri.EscapeDataString(title)}");
        await Expect(Page.GetByTestId("course-card")).ToContainTextAsync("Edited by a Playwright test.");

        // Delete
        await Page.GotoAsync("/Admin/Courses");
        await Page.GetByRole(AriaRole.Link, new() { Name = $"Delete {title}" }).ClickAsync();
        await Page.GetByTestId("confirm-delete").ClickAsync();
        await Expect(Page.GetByTestId("status-message")).ToContainTextAsync("The course was deleted.");
        await Expect(Page.GetByTestId("admin-course-table")).Not.ToContainTextAsync(title);
    }

    [Fact]
    public async Task The_admin_dashboard_links_to_users_and_messages()
    {
        await SignInAsync(TestAccounts.Admin);
        await Page.GotoAsync("/Admin");
        await Expect(Page.GetByTestId("admin-dashboard")).ToBeVisibleAsync();

        await Page.GetByRole(AriaRole.Link, new() { Name = "Users" }).First.ClickAsync();
        await Expect(Page.GetByTestId("users-table")).ToContainTextAsync(TestAccounts.Member.Email);

        await Page.GotoAsync("/Admin/Messages");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Contact messages" })).ToBeVisibleAsync();
    }
}
