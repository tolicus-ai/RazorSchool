using System.Security.Claims;

namespace RazorSchool.Web.Security;

/// <summary>Small helpers so pages never have to remember claim type names.</summary>
public static class ClaimsPrincipalExtensions
{
    public static bool IsSignedIn(this ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true;

    /// <summary>The Identity user id, or throws when called for an anonymous user.</summary>
    public static string GetRequiredUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The current user is not signed in.");

    public static string GetDisplayName(this ClaimsPrincipal user) =>
        user.FindFirstValue(AppClaimTypes.DisplayName)
        ?? user.Identity?.Name
        ?? "guest";
}
