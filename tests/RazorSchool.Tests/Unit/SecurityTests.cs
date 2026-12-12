using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using RazorSchool.Web.Models;
using RazorSchool.Web.Security;

namespace RazorSchool.Tests.Unit;

public sealed class FileOwnerAuthorizationHandlerTests
{
    private static readonly StoredFile File = new()
    {
        OwnerId = "owner",
        OriginalName = "a.txt",
        StoredName = "x.txt",
        ContentType = "text/plain",
    };

    private static ClaimsPrincipal User(string id, params string[] roles) => new(new ClaimsIdentity(
        roles.Select(r => new Claim(ClaimTypes.Role, r)).Prepend(new Claim(ClaimTypes.NameIdentifier, id)),
        authenticationType: "Test"));

    private static async Task<bool> IsAllowedAsync(ClaimsPrincipal user)
    {
        var context = new AuthorizationHandlerContext([new FileOwnerRequirement()], user, File);
        await new FileOwnerAuthorizationHandler().HandleAsync(context);
        return context.HasSucceeded;
    }

    [Fact]
    public async Task The_owner_is_allowed() => Assert.True(await IsAllowedAsync(User("owner")));

    [Fact]
    public async Task Another_member_is_not() => Assert.False(await IsAllowedAsync(User("someone-else", Roles.Member)));

    [Fact]
    public async Task An_admin_is_allowed() => Assert.True(await IsAllowedAsync(User("admin", Roles.Admin)));

    [Fact]
    public async Task An_anonymous_user_is_not() => Assert.False(await IsAllowedAsync(new ClaimsPrincipal(new ClaimsIdentity())));
}

public sealed class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void Reads_id_and_display_name_from_claims()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "42"), new Claim(ClaimTypes.Name, "ada@x.y"), new Claim(AppClaimTypes.DisplayName, "Ada")],
            "Test"));

        Assert.True(user.IsSignedIn());
        Assert.Equal("42", user.GetRequiredUserId());
        Assert.Equal("Ada", user.GetDisplayName());
    }

    [Fact]
    public void Anonymous_users_have_no_id()
    {
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());

        Assert.False(anonymous.IsSignedIn());
        Assert.Equal("guest", anonymous.GetDisplayName());
        Assert.Throws<InvalidOperationException>(() => anonymous.GetRequiredUserId());
    }
}
