namespace RazorSchool.Web.Security;

/// <summary>Role names. Constants avoid typos in attributes such as [Authorize(Roles = Roles.Admin)].</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Member = "Member";

    public static readonly IReadOnlyList<string> All = [Admin, Member];
}

/// <summary>Named authorization policies, registered in <c>Program.cs</c>.</summary>
public static class Policies
{
    /// <summary>Any signed-in user.</summary>
    public const string Members = "Members";

    /// <summary>Users in the <see cref="Roles.Admin"/> role.</summary>
    public const string AdminOnly = "AdminOnly";

    /// <summary>Resource-based: the user owns the file (or is an admin).</summary>
    public const string FileOwner = "FileOwner";

    public static readonly IReadOnlyList<string> All = [Members, AdminOnly];
}

/// <summary>Custom claim types issued by <see cref="AppClaimsPrincipalFactory"/>.</summary>
public static class AppClaimTypes
{
    public const string DisplayName = "razorschool:display_name";
    public const string MemberSince = "razorschool:member_since";
}
