using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace RazorSchool.Web.Pages.Account;

/// <summary>The cookie handler sends signed-in users here when a policy says no (HTTP 403 "forbid").</summary>
public sealed class AccessDeniedModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public void OnGet()
    {
    }
}
