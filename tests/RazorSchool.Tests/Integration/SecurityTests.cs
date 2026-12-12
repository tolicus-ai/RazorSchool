using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using RazorSchool.Tests.Infrastructure;
using RazorSchool.TestSupport;
using RazorSchool.Web.Models;
using RazorSchool.Web.Security;

namespace RazorSchool.Tests.Integration;

public sealed class AuthenticationTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    private static Dictionary<string, string> RegistrationForm(TestAccount account, string? confirm = null) => new()
    {
        ["Input.DisplayName"] = account.DisplayName,
        ["Input.Email"] = account.Email,
        ["Input.Password"] = account.Password,
        ["Input.ConfirmPassword"] = confirm ?? account.Password,
    };

    [Fact]
    public async Task Registering_signs_the_new_member_in()
    {
        var client = factory.CreateNonRedirectingClient();
        var account = TestAccounts.NewMember("Grace Hopper");

        var response = await client.PostFormAsync("/Account/Register", RegistrationForm(account));
        var members = await client.FollowRedirectAsync(response);

        Assert.Equal("/Members", response.RedirectPath());
        Assert.Contains("Welcome, Grace Hopper!", members);
        Assert.Contains("Welcome to RazorSchool, Grace Hopper!", members); // TempData status message
    }

    [Fact]
    public async Task Registration_errors_are_shown_on_the_form()
    {
        var client = factory.CreateClient();
        var weak = TestAccounts.NewMember() with { Password = "password1" };

        var duplicate = await client.PostFormAsync("/Account/Register", RegistrationForm(TestAccounts.Member));
        var mismatch = await client.PostFormAsync("/Account/Register", RegistrationForm(TestAccounts.NewMember(), confirm: "Different123!"));
        var weakPassword = await client.PostFormAsync("/Account/Register", RegistrationForm(weak));

        Assert.Contains("is already taken", await duplicate.Content.ReadAsStringAsync());
        Assert.Contains("The passwords do not match.", await mismatch.Content.ReadAsStringAsync());
        Assert.Contains("Passwords must have at least one uppercase", await weakPassword.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Wrong_password_shows_a_generic_error()
    {
        var response = await factory.CreateClient().SignInAsync(TestAccounts.Member with { Password = "Wrong123!" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Invalid e-mail or password.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Sign_in_returns_to_a_local_return_url_only()
    {
        var local = await factory.CreateNonRedirectingClient().SignInAsync(TestAccounts.Member, returnUrl: "/Members/Profile");
        var external = await factory.CreateNonRedirectingClient().SignInAsync(TestAccounts.Member, returnUrl: "https://evil.example.com/");

        Assert.Equal("/Members/Profile", local.RedirectPath());
        Assert.Equal("/", external.RedirectPath()); // open redirect prevented
    }

    [Fact]
    public async Task Accounts_are_locked_after_five_failures()
    {
        var client = factory.CreateClient();
        var account = TestAccounts.NewMember();
        await client.PostFormAsync("/Account/Register", RegistrationForm(account));
        var anonymous = factory.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            await anonymous.SignInAsync(account with { Password = "Wrong123!" });
        }

        var response = await anonymous.SignInAsync(account); // even the right password fails now

        Assert.Contains("This account is locked", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Signing_out_removes_access()
    {
        var client = await factory.CreateSignedInClientAsync(TestAccounts.Member);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Members")).StatusCode);

        var signOut = await client.PostFormAsync("/", new Dictionary<string, string>(), "/Account/Logout");
        var afterwards = await client.GetAsync("/Members");

        Assert.Equal("/", signOut.RedirectPath());
        Assert.Equal(HttpStatusCode.Redirect, afterwards.StatusCode);
        Assert.StartsWith("/Account/Login", afterwards.RedirectPath());
    }

    [Fact]
    public async Task Changing_the_display_name_refreshes_the_cookie()
    {
        var account = TestAccounts.NewMember("Old Name");
        var client = factory.CreateNonRedirectingClient();
        await client.PostFormAsync("/Account/Register", RegistrationForm(account));

        var response = await client.PostFormAsync("/Members/Profile", new Dictionary<string, string> { ["DisplayName"] = "New Name" });
        var page = await client.FollowRedirectAsync(response);

        Assert.Matches(new Regex("data-testid=\"nav-user\"[^>]*>[^<]*<i[^>]*></i>\\s*New Name"), page); // the navigation bar
        Assert.DoesNotContain("Old Name", page);
    }
}

public sealed class AuthorizationTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    public static TheoryData<string> MemberPages => new("/Members", "/Members/Profile", "/Members/MyCourses", "/Members/Files");

    public static TheoryData<string> AdminPages => new("/Admin", "/Admin/Courses", "/Admin/Courses/Create", "/Admin/Users", "/Admin/Messages");

    [Theory]
    [MemberData(nameof(MemberPages))]
    [MemberData(nameof(AdminPages))]
    public async Task Anonymous_visitors_are_sent_to_the_sign_in_page(string page)
    {
        var response = await factory.CreateNonRedirectingClient().GetAsync(page);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/Account/Login?ReturnUrl={Uri.EscapeDataString(page)}", response.RedirectPath());
    }

    [Theory]
    [MemberData(nameof(MemberPages))]
    public async Task Members_can_open_member_pages(string page)
    {
        var client = await factory.CreateSignedInClientAsync(TestAccounts.Member);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(page)).StatusCode);
    }

    [Theory]
    [MemberData(nameof(AdminPages))]
    public async Task Members_are_denied_admin_pages(string page)
    {
        var client = await factory.CreateSignedInClientAsync(TestAccounts.Member);

        var response = await client.GetAsync(page);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/AccessDenied", response.RedirectPath());
    }

    [Theory]
    [MemberData(nameof(MemberPages))]
    [MemberData(nameof(AdminPages))]
    public async Task Admins_can_open_everything(string page)
    {
        var client = await factory.CreateSignedInClientAsync(TestAccounts.Admin);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(page)).StatusCode);
    }

    [Fact]
    public async Task Authorization_lesson_evaluates_policies_for_the_current_user()
    {
        var anonymous = await factory.CreateClient().GetStringAsync("/Security/Authorization");
        var member = await (await factory.CreateSignedInClientAsync(TestAccounts.Member)).GetStringAsync("/Security/Authorization");
        var admin = await (await factory.CreateSignedInClientAsync(TestAccounts.Admin)).GetStringAsync("/Security/Authorization");

        Assert.Equal(["Denied", "Denied"], PolicyResults(anonymous));
        Assert.Equal(["Allowed", "Denied"], PolicyResults(member));
        Assert.Equal(["Allowed", "Allowed"], PolicyResults(admin));
    }

    [Fact]
    public async Task Admins_can_grant_and_revoke_the_admin_role()
    {
        var admin = await factory.CreateSignedInClientAsync(TestAccounts.Admin);
        var otherId = await UserIdAsync(TestAccounts.OtherMember);

        await admin.PostFormAsync("/Admin/Users", new Dictionary<string, string>(), $"/Admin/Users?handler=ToggleAdmin&id={otherId}");
        var granted = await IsAdminAsync(TestAccounts.OtherMember);
        await admin.PostFormAsync("/Admin/Users", new Dictionary<string, string>(), $"/Admin/Users?handler=ToggleAdmin&id={otherId}");
        var revoked = await IsAdminAsync(TestAccounts.OtherMember);

        Assert.True(granted);
        Assert.False(revoked);
    }

    [Fact]
    public async Task Admins_cannot_remove_their_own_role()
    {
        var admin = await factory.CreateSignedInClientAsync(TestAccounts.Admin);
        var adminId = await UserIdAsync(TestAccounts.Admin);

        var response = await admin.PostFormAsync("/Admin/Users", new Dictionary<string, string>(), $"/Admin/Users?handler=ToggleAdmin&id={adminId}");
        var page = await admin.FollowRedirectAsync(response);

        Assert.Contains("You cannot change your own admin role.", page);
        Assert.True(await IsAdminAsync(TestAccounts.Admin));
    }

    private static List<string> PolicyResults(string html) =>
        [.. new[] { Policies.Members, Policies.AdminOnly }.Select(policy =>
        {
            var row = html[html.IndexOf($"data-policy=\"{policy}\"", StringComparison.Ordinal)..];
            row = row[..row.IndexOf("</tr>", StringComparison.Ordinal)];
            return row.Contains(">Allowed<", StringComparison.Ordinal) ? "Allowed" : "Denied";
        })];

    private async Task<string> UserIdAsync(TestAccount account)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        return (await users.FindByEmailAsync(account.Email))!.Id;
    }

    private async Task<bool> IsAdminAsync(TestAccount account)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        return await users.IsInRoleAsync((await users.FindByEmailAsync(account.Email))!, Roles.Admin);
    }
}
