using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Security;

namespace RazorSchool.Web.Pages.Security;

public sealed record PolicyCheck(string Policy, string Requirement, bool Allowed);

public sealed record ProtectedPage(string Page, string ProtectedBy, string? Policy);

/// <summary>
/// A public page that evaluates the authorization policies for whoever is looking at it.
/// IAuthorizationService is the same service the framework uses for [Authorize] and folder conventions.
/// </summary>
public sealed class AuthorizationModel(IAuthorizationService authorization) : PageModel
{
    public IReadOnlyList<PolicyCheck> PolicyChecks { get; private set; } = [];

    public IReadOnlyList<ProtectedPage> ProtectedPages { get; } =
    [
        new("/Members/Index", "Folder convention: AuthorizeFolder(\"/Members\", Policies.Members)", Policies.Members),
        new("/Members/Files/Index", "Same folder convention; downloads also use the resource-based FileOwner policy", Policies.Members),
        new("/Admin/Index", "Folder convention: AuthorizeFolder(\"/Admin\", Policies.AdminOnly)", Policies.AdminOnly),
        new("/Admin/Users", "Folder convention AND [Authorize(Roles = Roles.Admin)] on the page model", Policies.AdminOnly),
    ];

    public async Task OnGetAsync()
    {
        var checks = new List<PolicyCheck>();
        foreach (var (policy, requirement) in new[]
                 {
                     (Policies.Members, "RequireAuthenticatedUser()"),
                     (Policies.AdminOnly, $"RequireRole(\"{Roles.Admin}\")"),
                 })
        {
            var result = await authorization.AuthorizeAsync(User, policy);
            checks.Add(new PolicyCheck(policy, requirement, result.Succeeded));
        }

        PolicyChecks = checks;
    }

    public bool IsAllowed(string? policy) =>
        policy is null || PolicyChecks.FirstOrDefault(c => c.Policy == policy)?.Allowed == true;
}
