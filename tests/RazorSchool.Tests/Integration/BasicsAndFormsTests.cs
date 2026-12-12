using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RazorSchool.Tests.Infrastructure;
using RazorSchool.TestSupport;

namespace RazorSchool.Tests.Integration;

public sealed class PageHandlersTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    [Theory]
    [InlineData("/Basics/PageHandlers/Ada", "Ada")] // route value
    [InlineData("/Basics/PageHandlers?name=Grace", "Grace")] // query string
    [InlineData("/Basics/PageHandlers", "(nothing)")]
    public async Task Name_is_bound_from_route_or_query(string url, string expected)
    {
        var html = await factory.CreateClient().GetStringAsync(url);

        Assert.Contains($"<strong>{expected}</strong>", html);
    }

    [Fact]
    public async Task Named_post_handlers_update_the_counter()
    {
        var client = factory.CreateClient();
        var fields = new Dictionary<string, string> { ["Counter"] = "41" };

        var added = await (await client.PostFormAsync("/Basics/PageHandlers", fields, "/Basics/PageHandlers?handler=Add&amount=1")).Content.ReadAsStringAsync();
        var reset = await (await client.PostFormAsync("/Basics/PageHandlers", fields, "/Basics/PageHandlers?handler=Reset")).Content.ReadAsStringAsync();

        Assert.Contains("data-testid=\"counter\">42<", added);
        Assert.Contains("OnPostAdd(1)", added); // the lifecycle timeline
        Assert.Contains("data-testid=\"counter\">0<", reset);
    }

    [Fact]
    public async Task Handlers_can_return_json_text_files_and_redirects()
    {
        var client = factory.CreateNonRedirectingClient();

        var json = await client.GetAsync("/Basics/PageHandlers?handler=Json");
        var text = await client.GetAsync("/Basics/PageHandlers?handler=Text");
        var file = await client.GetAsync("/Basics/PageHandlers?handler=File");
        var redirect = await client.GetAsync("/Basics/PageHandlers?handler=Redirect");
        var missing = await client.GetAsync("/Basics/PageHandlers?handler=Missing");

        Assert.Equal(3, JsonDocument.Parse(await json.Content.ReadAsStringAsync()).RootElement.GetProperty("lesson").GetInt32());
        Assert.Equal("text/plain", text.Content.Headers.ContentType!.MediaType);
        Assert.Equal("hello.txt", file.Content.Headers.ContentDisposition!.FileName);
        Assert.Equal("/Basics/PageHandlers/Redirected", redirect.RedirectPath());
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}

public sealed class ContactFormTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    private static Dictionary<string, string> ValidForm(string subject) => new()
    {
        ["Input.Name"] = "Ada",
        ["Input.Email"] = "ada@example.com",
        ["Input.Topic"] = "1",
        ["Input.Subject"] = subject,
        ["Input.Message"] = "I would like to know more about the courses.",
    };

    [Fact]
    public async Task Empty_form_is_redisplayed_with_errors()
    {
        var response = await factory.CreateClient().PostFormAsync("/Forms/Contact", new Dictionary<string, string>());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Please tell us your name.", html);
        Assert.Contains("Please choose a topic.", html);
        Assert.Contains("The Subject field is required.", html);
    }

    [Fact]
    public async Task Cross_field_rule_is_checked_on_the_server()
    {
        var form = ValidForm("Crash");
        form["Input.Topic"] = "3"; // Technical
        form["Input.Message"] = "It crashes.";

        var html = await (await factory.CreateClient().PostFormAsync("/Forms/Contact", form)).Content.ReadAsStringAsync();

        Assert.Contains("at least 30 characters", html);
    }

    [Fact]
    public async Task Valid_message_is_saved_and_followed_by_a_redirect()
    {
        var client = factory.CreateNonRedirectingClient();
        var subject = $"Question {Guid.NewGuid():N}";

        var response = await client.PostFormAsync("/Forms/Contact", ValidForm(subject));
        var page = await client.FollowRedirectAsync(response);

        Assert.StartsWith("/Forms/Contact", response.RedirectPath());
        Assert.Contains("Thank you, Ada! Your message has been sent.", page);
        Assert.True(await factory.WithDbAsync(db => db.ContactMessages.AnyAsync(m => m.Subject == subject)));
    }

    [Fact]
    public async Task Posts_without_an_antiforgery_token_are_rejected()
    {
        var response = await factory.CreateClient().PostAsync("/Forms/Contact", new FormUrlEncodedContent(ValidForm("No token")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Server_only_mode_leaves_out_the_validation_scripts()
    {
        var client = factory.CreateClient();

        var normal = await client.GetStringAsync("/Forms/Contact");
        var serverOnly = await client.GetStringAsync("/Forms/Contact?serverOnly=true");

        Assert.Contains("jquery.validate.unobtrusive", normal);
        Assert.DoesNotContain("jquery.validate.unobtrusive", serverOnly);
    }
}

public sealed class InputControlsTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    [Fact]
    public async Task Every_input_type_is_bound()
    {
        var form = new List<KeyValuePair<string, string>>
        {
            new("Input.PlanName", "My plan"),
            new("Input.Age", "30"),
            new("Input.StartDate", "2027-01-15"),
            new("Input.Level", "Intermediate"),
            new("Input.FirstCourseId", "1"),
            new("Input.Topics", "Razor"),
            new("Input.Topics", "Testing"),
            new("Input.HoursPerWeek", "8"),
            new("Input.Newsletter", "true"),
            new("Input.Notes", "See you there"),
        };
        var client = factory.CreateClient();
        var token = await client.GetAntiforgeryTokenAsync("/Forms/InputControls");
        form.Add(new("__RequestVerificationToken", token));

        var html = await (await client.PostAsync("/Forms/InputControls", new FormUrlEncodedContent(form))).Content.ReadAsStringAsync();

        Assert.Contains("data-testid=\"binding-result\"", html);
        Assert.Contains("[Razor, Testing] (2)", html);
        Assert.Contains("<td>Intermediate</td>", html);
        Assert.Contains("<td>True</td>", html); // Newsletter
        Assert.Contains("<code>Input.Topics</code></td><td>Razor,Testing</td>", html); // raw form data
    }

    [Fact]
    public async Task Invalid_values_become_model_errors()
    {
        var response = await factory.CreateClient().PostFormAsync("/Forms/InputControls", new Dictionary<string, string>
        {
            ["Input.PlanName"] = "Plan",
            ["Input.Age"] = "5",
            ["Input.StartDate"] = "not a date",
        });
        var html = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("data-testid=\"binding-result\"", html);
        Assert.Contains("The field Age must be between 16 and 99.", html);
        Assert.Contains("Pick your level.", html);
        Assert.Contains("is not valid for Start date", html);
    }
}
