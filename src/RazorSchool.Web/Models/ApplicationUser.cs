using Microsoft.AspNetCore.Identity;

namespace RazorSchool.Web.Models;

/// <summary>
/// ASP.NET Core Identity user, extended with our own columns.
/// Identity already provides Id, UserName, Email, PasswordHash, lockout fields and more.
/// </summary>
public sealed class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;

    public DateTime RegisteredAtUtc { get; set; }
}
