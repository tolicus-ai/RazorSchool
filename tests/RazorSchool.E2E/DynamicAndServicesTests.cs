using RazorSchool.E2E.Infrastructure;

namespace RazorSchool.E2E;

public sealed class DynamicContentTests(AppFixture app) : BrowserTest(app)
{
    [Fact]
    public async Task Live_search_updates_the_results_while_typing()
    {
        await Page.GotoAsync("/Dynamic");
        await Expect(Page.GetByTestId("search-count")).ToContainTextAsync("course(s) found"); // initial load

        await Page.GetByLabel("Type to search the catalog").PressSequentiallyAsync("testing");

        var results = Page.GetByTestId("search-results");
        await Expect(results.GetByTestId("course-card")).ToHaveCountAsync(1);
        await Expect(results).ToContainTextAsync("Testing Razor Pages");
        Assert.Empty(JavaScriptErrors);
    }

    [Fact]
    public async Task Json_and_view_component_handlers_refresh_parts_of_the_page()
    {
        await Page.GotoAsync("/Dynamic");

        await Page.GetByTestId("load-stats").ClickAsync();
        await Expect(Page.GetByTestId("stats-json")).ToContainTextAsync("\"publishedCourses\"");

        await Page.GetByTestId("refresh-widget").ClickAsync();
        await Expect(Page.Locator("#stats-widget").GetByTestId("site-stats")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Fetch_posts_need_the_antiforgery_token()
    {
        await Page.GotoAsync("/Dynamic");

        await Page.GetByTestId("echo-send").ClickAsync();
        await Expect(Page.GetByTestId("echo-result")).ToContainTextAsync("HTTP 200");
        await Expect(Page.GetByTestId("echo-result")).ToContainTextAsync("HELLO RAZOR PAGES");

        await Page.GetByTestId("echo-send-no-token").ClickAsync();
        await Expect(Page.GetByTestId("echo-result")).ToContainTextAsync("HTTP 400");
    }
}

public sealed class ServicesTests(AppFixture app) : BrowserTest(app)
{
    private async Task<string> IdAsync(string lifetime) =>
        await Page.Locator($"[data-lifetime='{lifetime}'] td code").First.InnerTextAsync();

    [Fact]
    public async Task Scoped_ids_change_per_request_singletons_do_not()
    {
        await Page.GotoAsync("/Services/DependencyInjection");
        var scoped = await IdAsync("scoped");
        var singleton = await IdAsync("singleton");

        await Page.ReloadAsync();

        Assert.NotEqual(scoped, await IdAsync("scoped"));
        Assert.Equal(singleton, await IdAsync("singleton"));
    }

    [Fact]
    public async Task The_keyed_greeter_answers()
    {
        await Page.GotoAsync("/Services/DependencyInjection");

        await Page.GetByLabel("Your name").FillAsync("Ada");
        await Page.GetByLabel("Casual").CheckAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Greet me" }).ClickAsync();

        await Expect(Page.GetByTestId("greeting")).ToHaveTextAsync("Hey Ada! Great to see you.");
    }

    [Fact]
    public async Task Running_the_report_shows_its_trace_and_logs()
    {
        await Page.GotoAsync("/Services/Diagnostics");

        await Page.GetByTestId("run-report").ClickAsync();

        var trace = Page.GetByTestId("selected-trace");
        await Expect(trace).ToContainTextAsync("Report.Generate");
        await Expect(trace).ToContainTextAsync("Report.Render");
        await Expect(Page.GetByTestId("recent-logs")).ToContainTextAsync("Report finished");

        await Page.GetByLabel("Message").FillAsync("Playwright was here");
        await Page.GetByTestId("write-log").ClickAsync();
        await Expect(Page.GetByTestId("recent-logs")).ToContainTextAsync("Diagnostics page says: Playwright was here");
    }
}
