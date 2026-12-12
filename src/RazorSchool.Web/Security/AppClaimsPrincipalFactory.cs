using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Security;

/// <summary>
/// Identity calls this factory when a user signs in to build the <see cref="ClaimsPrincipal"/>
/// that is stored in the authentication cookie. We replace the default registration in
/// <c>Program.cs</c> to add our own claims: a nice example of swapping a framework service via DI.
/// </summary>
public sealed class AppClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        identity.AddClaim(new Claim(AppClaimTypes.DisplayName, user.DisplayName));
        identity.AddClaim(new Claim(
            AppClaimTypes.MemberSince,
            user.RegisteredAtUtc.ToString("O", CultureInfo.InvariantCulture)));

        return identity;
    }
}
