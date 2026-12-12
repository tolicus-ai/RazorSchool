using System.Text.RegularExpressions;
using RazorSchool.E2E.Infrastructure;

namespace RazorSchool.E2E;

public sealed class FormsTests(AppFixture app) : BrowserTest(app)
{
    [Fact]
    public async Task Contact_form_validates_in_the_browser_without_a_request()
    {
        var posts = 0;
        Page.Request += (_, request) => posts += request.Method == "POST" ? 1 : 0;
        await Page.GotoAsync("/Forms/Contact");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Send message" }).ClickAsync();

        // Scoped to the form: the page also shows its own source code, which contains the same texts.
        var form = Page.GetByTestId("contact-form");
        await Expect(form.GetByText("Please tell us your name.")).ToBeVisibleAsync();
        await Expect(form.GetByText("Please choose a topic.")).ToBeVisibleAsync();
        Assert.Equal(0, posts); // jQuery Validation stopped the submit
    }

    [Fact]
    public async Task Contact_form_sends_a_message_and_shows_a_confirmation()
    {
        await Page.GotoAsync("/Forms/Contact");

        await Page.GetByLabel("Your name").FillAsync("Ada");
        await Page.GetByLabel("E-mail address").FillAsync("ada@example.com");
        await Page.GetByLabel("Topic").SelectOptionAsync(new SelectOptionValue { Label = "About a course" });
        await Page.GetByLabel("Subject").FillAsync("Course question");
        await Page.GetByLabel("Message").FillAsync("When does the next Razor course start?");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Send message" }).ClickAsync();

        await Expect(Page.GetByTestId("status-message")).ToContainTextAsync("Thank you, Ada! Your message has been sent.");
        await Expect(Page.GetByLabel("Your name")).ToBeEmptyAsync(); // a fresh form after Post/Redirect/Get
    }

    [Fact]
    public async Task Server_side_rules_still_apply_when_client_validation_is_off()
    {
        await Page.GotoAsync("/Forms/Contact");
        await Page.GetByTestId("server-only-link").ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("serverOnly=true", RegexOptions.IgnoreCase));

        await Page.GetByLabel("Your name").FillAsync("Ada");
        await Page.GetByLabel("E-mail address").FillAsync("ada@example.com");
        await Page.GetByLabel("Topic").SelectOptionAsync(new SelectOptionValue { Label = "Technical problem" });
        await Page.GetByLabel("Subject").FillAsync("Crash");
        await Page.GetByLabel("Message").FillAsync("It crashes.");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Send message" }).ClickAsync();

        await Expect(Page.GetByTestId("contact-form").GetByText("at least 30 characters")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Subject")).ToHaveValueAsync("Crash"); // the posted values are kept
    }

    [Fact]
    public async Task Input_controls_are_bound_to_typed_values()
    {
        await Page.GotoAsync("/Forms/InputControls");

        await Page.GetByLabel("Plan name").FillAsync("Become a Razor expert");
        await Page.GetByLabel("Age").FillAsync("30");
        await Page.GetByLabel("Start date").FillAsync("2027-01-15");
        await Page.GetByLabel("First course").SelectOptionAsync(new SelectOptionValue { Label = "Razor Syntax in Depth" });
        await Page.GetByLabel("Intermediate", new() { Exact = true }).CheckAsync();
        await Page.GetByLabel("Razor", new() { Exact = true }).CheckAsync();
        await Page.GetByLabel("Testing", new() { Exact = true }).CheckAsync();
        await Page.GetByLabel("Send me the weekly newsletter").CheckAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Submit plan" }).ClickAsync();

        var result = Page.GetByTestId("binding-result");
        await Expect(result).ToContainTextAsync("Become a Razor expert");
        await Expect(result).ToContainTextAsync("[Razor, Testing] (2)");
        await Expect(result).ToContainTextAsync("Razor Syntax in Depth");
        await Expect(result.Locator("tr", new() { HasText = "Newsletter" })).ToContainTextAsync("True");
    }

    [Fact]
    public async Task Named_handlers_update_the_counter()
    {
        await Page.GotoAsync("/Basics/PageHandlers");

        await Page.GetByTestId("add-one").ClickAsync();
        await Expect(Page.GetByTestId("counter")).ToHaveTextAsync("1");
        await Page.GetByTestId("add-one").ClickAsync();
        await Expect(Page.GetByTestId("counter")).ToHaveTextAsync("2");
        await Page.GetByRole(AriaRole.Button, new() { Name = "+10" }).ClickAsync();

        await Expect(Page.GetByTestId("counter")).ToHaveTextAsync("12");
        await Expect(Page.GetByTestId("timeline")).ToContainTextAsync("OnPostAdd(10)");
    }
}
