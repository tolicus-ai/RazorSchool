namespace RazorSchool.Web.Data;

/// <summary>
/// Bound from the "Seed" configuration section (options pattern).
/// Demo accounts are configured in appsettings.Development.json only,
/// so a production deployment never gets a well-known password.
/// </summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    /// <summary>Insert the sample course catalog when the table is empty.</summary>
    public bool SampleCourses { get; set; } = true;

    /// <summary>Show the demo accounts on the login page (development only).</summary>
    public bool ShowDemoAccounts { get; set; }

    public List<SeedAccount> Accounts { get; set; } = [];
}

public sealed class SeedAccount
{
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;
}
