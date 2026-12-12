using System.Text.RegularExpressions;
using RazorSchool.E2E.Infrastructure;
using RazorSchool.TestSupport;

namespace RazorSchool.E2E;

public sealed class SecurityTests(AppFixture app) : BrowserTest(app)
{
    [Fact]
    public async Task A_visitor_registers_lands_in_the_members_area_and_signs_out()
    {
        var account = await RegisterNewMemberAsync("Grace Hopper");

        await Expect(Page).ToHaveURLAsync(new Regex("/Members$"));
        await Expect(Page.GetByTestId("nav-user")).ToContainTextAsync(account.DisplayName);
        await Expect(Page.GetByTestId("status-message")).ToContainTextAsync("Welcome to RazorSchool");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Sign out" }).ClickAsync();

        await Expect(Page.GetByTestId("status-message")).ToContainTextAsync("You have been signed out.");
        await Expect(Page.Locator("#mainNav").GetByRole(AriaRole.Link, new() { Name = "Sign in", Exact = true })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Register_form_checks_the_password_confirmation_in_the_browser()
    {
        await Page.GotoAsync("/Account/Register");

        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync("Student123!");
        await Page.GetByLabel("Confirm password").FillAsync("Different123!");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Register" }).ClickAsync();

        await Expect(Page.GetByTestId("register-form").GetByText("The passwords do not match.")).ToBeVisibleAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Register$"));
    }

    [Fact]
    public async Task A_protected_page_sends_you_to_sign_in_and_back()
    {
        await Page.GotoAsync("/Members/MyCourses");

        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login\\?ReturnUrl=%2FMembers%2FMyCourses"));
        await Expect(Page.GetByTestId("return-url-notice")).ToContainTextAsync("/Members/MyCourses");

        await FillSignInFormAsync(TestAccounts.Member);

        await Expect(Page).ToHaveURLAsync(new Regex("/Members/MyCourses$"));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "My courses" })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_wrong_password_shows_an_error()
    {
        await Page.GotoAsync("/Account/Login");

        await FillSignInFormAsync(TestAccounts.Member with { Password = "Wrong123!" });

        await Expect(Page.GetByTestId("login-form").GetByText("Invalid e-mail or password.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Members_are_denied_the_admin_area()
    {
        await SignInAsync(TestAccounts.Member);

        await Page.GotoAsync("/Admin");

        await Expect(Page).ToHaveURLAsync(new Regex("/Account/AccessDenied"));
        await Expect(Page.GetByTestId("access-denied")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Authorization_lesson_reflects_the_signed_in_user()
    {
        await Page.GotoAsync("/Security/Authorization");
        await Expect(Page.GetByTestId("who-am-i")).ToContainTextAsync("anonymous");
        await Expect(Page.Locator("[data-policy='Members']")).ToContainTextAsync("Denied");

        await SignInAsync(TestAccounts.Admin);
        await Page.GotoAsync("/Security/Authorization");

        await Expect(Page.GetByTestId("who-am-i")).ToContainTextAsync(TestAccounts.Admin.DisplayName);
        await Expect(Page.Locator("[data-policy='AdminOnly']")).ToContainTextAsync("Allowed");
    }

    [Fact]
    public async Task Profile_changes_show_up_in_the_navigation_bar()
    {
        await RegisterNewMemberAsync("Before Change");
        await Page.GotoAsync("/Members/Profile");

        await Page.GetByLabel("Display name").FillAsync("After Change");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();

        await Expect(Page.GetByTestId("status-message")).ToContainTextAsync("Your profile was updated.");
        await Expect(Page.GetByTestId("nav-user")).ToContainTextAsync("After Change");
        await Expect(Page.GetByTestId("claims-table")).ToContainTextAsync("After Change");
    }
}
