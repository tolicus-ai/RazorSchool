namespace RazorSchool.TestSupport;

public sealed record TestAccount(string Email, string Password, string DisplayName, string Role);

/// <summary>Accounts seeded into every test database through configuration (see <see cref="RazorSchoolFactory"/>).</summary>
public static class TestAccounts
{
    public static readonly TestAccount Admin = new("admin@test.local", "Admin123!", "Test Admin", "Admin");

    public static readonly TestAccount Member = new("member@test.local", "Member123!", "Test Member", "Member");

    public static readonly TestAccount OtherMember = new("other@test.local", "Other123!", "Other Member", "Member");

    public static readonly IReadOnlyList<TestAccount> All = [Admin, Member, OtherMember];

    /// <summary>A fresh, unique account for tests that register users.</summary>
    public static TestAccount NewMember(string displayName = "New Student")
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        return new TestAccount($"student-{id}@test.local", "Student123!", displayName, "Member");
    }
}
