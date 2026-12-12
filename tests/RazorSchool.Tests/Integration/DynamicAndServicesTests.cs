using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using RazorSchool.Tests.Infrastructure;
using RazorSchool.TestSupport;
using RazorSchool.Web.Data;

namespace RazorSchool.Tests.Integration;

public sealed partial class DynamicContentTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    [Fact]
    public async Task Search_handler_returns_a_html_fragment()
    {
        var response = await factory.CreateClient().GetAsync("/Dynamic?handler=Search&term=testing");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal("text/html", response.Content.Headers.ContentType!.MediaType);
        Assert.DoesNotContain("<html", html); // no layout
        Assert.Contains("Testing Razor Pages", html);
        Assert.Contains("course(s) found", html);
    }

    [Fact]
    public async Task Stats_handler_returns_json()
    {
        var published = SampleCourses.Create(DateTime.UtcNow).Count(c => c.IsPublished);

        var json = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/Dynamic?handler=Stats");

        Assert.Equal(published, json.GetProperty("publishedCourses").GetInt32());
        Assert.Equal(TestAccounts.All.Count, json.GetProperty("members").GetInt32());
    }

    [Fact]
    public async Task Widget_handler_renders_the_view_component_alone()
    {
        var html = await factory.CreateClient().GetStringAsync("/Dynamic?handler=StatsWidget");

        Assert.Contains("data-testid=\"site-stats\"", html);
        Assert.DoesNotContain("<html", html);
    }

    [Fact]
    public async Task Json_post_requires_the_antiforgery_header()
    {
        var client = factory.CreateClient();
        var page = await client.GetStringAsync("/Dynamic"); // also sets the antiforgery cookie
        var token = WebUtility.HtmlDecode(TokenAttribute().Match(page).Groups["token"].Value);

        var withoutToken = await client.PostAsJsonAsync("/Dynamic?handler=Echo", new { message = "hello" });

        using var request = new HttpRequestMessage(HttpMethod.Post, "/Dynamic?handler=Echo") { Content = JsonContent.Create(new { message = "hello" }) };
        request.Headers.Add("RequestVerificationToken", token);
        var withToken = await client.SendAsync(request);
        var json = await withToken.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, withoutToken.StatusCode);
        Assert.Equal(HttpStatusCode.OK, withToken.StatusCode);
        Assert.Equal("HELLO", json.GetProperty("shouted").GetString());
        Assert.Equal(5, json.GetProperty("length").GetInt32());
    }

    [GeneratedRegex("data-antiforgery-token=\"(?<token>[^\"]+)\"")]
    private static partial Regex TokenAttribute();
}

public sealed partial class ServicesLessonTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    [Fact]
    public async Task Service_lifetimes_behave_as_documented()
    {
        var client = factory.CreateClient();

        var first = await client.GetStringAsync("/Services/DependencyInjection");
        var second = await client.GetStringAsync("/Services/DependencyInjection");

        Assert.Equal(3, Ids(first, "transient").Distinct().Count()); // new every time
        Assert.Single(Ids(first, "scoped").Distinct()); // one per request...
        Assert.NotEqual(Ids(first, "scoped")[0], Ids(second, "scoped")[0]); // ...new for the next request
        Assert.Single(Ids(first, "singleton").Concat(Ids(second, "singleton")).Distinct()); // one, forever
    }

    [Theory]
    [InlineData("formal", "Good day, Ada. Welcome to RazorSchool.")]
    [InlineData("casual", "Hey Ada! Great to see you.")]
    public async Task Keyed_services_pick_the_greeter(string style, string expected)
    {
        var response = await factory.CreateClient().PostFormAsync(
            "/Services/DependencyInjection",
            new Dictionary<string, string> { ["Name"] = "Ada", ["Style"] = style },
            "/Services/DependencyInjection?handler=Greet");

        Assert.Contains(expected, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task FromServices_injects_into_a_single_handler() =>
        Assert.StartsWith("Server time (UTC)", await factory.CreateClient().GetStringAsync("/Services/DependencyInjection?handler=ServerTime"));

    [Fact]
    public async Task Running_the_report_records_a_trace_with_custom_spans()
    {
        var client = factory.CreateNonRedirectingClient();

        var response = await client.PostFormAsync("/Services/Diagnostics", new Dictionary<string, string> { ["fail"] = "true" }, "/Services/Diagnostics?handler=Report");
        var html = await client.FollowRedirectAsync(response);

        Assert.Matches("^/Services/Diagnostics\\?traceId=[0-9a-f]{32}$", response.RedirectPath());
        Assert.Contains("data-testid=\"selected-trace\"", html);
        foreach (var span in new[] { "Report.Generate", "Report.LoadCourses", "Report.Calculate", "Report.Render" })
        {
            Assert.Contains(span, html);
        }

        Assert.Contains("span-error", html); // the failed span is highlighted
        Assert.Contains("event: totals-calculated", html);
    }

    [Fact]
    public async Task Log_entries_are_captured_by_the_in_memory_provider()
    {
        var client = factory.CreateNonRedirectingClient();
        var text = $"hello from test {Guid.NewGuid():N}";

        var response = await client.PostFormAsync("/Services/Diagnostics", new Dictionary<string, string>
        {
            ["LogMessage"] = text,
            ["LogLevel"] = "Warning",
        }, "/Services/Diagnostics?handler=Log");
        var html = await client.FollowRedirectAsync(response);

        Assert.Contains($"Diagnostics page says: {text}", html);
    }

    private static List<string> Ids(string html, string lifetime)
    {
        var row = html[html.IndexOf($"data-lifetime=\"{lifetime}\"", StringComparison.Ordinal)..];
        row = row[..row.IndexOf("</tr>", StringComparison.Ordinal)];
        return OperationId().Matches(row).Select(m => m.Groups[1].Value).ToList();
    }

    [GeneratedRegex("<code>([0-9a-f]{8})</code>")]
    private static partial Regex OperationId();
}
