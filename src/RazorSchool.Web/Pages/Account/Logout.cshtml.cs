using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Pages.Account;

/// <summary>
/// Signing out changes state, so it only answers POST (with the anti-forgery token).
/// Otherwise any site could sign you out with an &lt;img src="/Account/Logout"&gt;.
/// </summary>
public sealed class LogoutModel(SignInManager<ApplicationUser> signInManager) : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAsync()
    {
        await signInManager.SignOutAsync(); // deletes the authentication cookie
        TempData.SetStatus("You have been signed out.", StatusKind.Info);
        return RedirectToPage("/Index");
    }
}
