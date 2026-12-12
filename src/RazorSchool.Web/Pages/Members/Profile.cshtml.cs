using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Data;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Pages.Members;

public sealed class ProfileModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : PageModel
{
    [BindProperty]
    [Required]
    [StringLength(Limits.PersonName, MinimumLength = 2)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public IReadOnlyList<string> UserRoles { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        await LoadAsync(user);
        DisplayName = user.DisplayName;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync(user);
            return Page();
        }

        user.DisplayName = DisplayName.Trim();
        await userManager.UpdateAsync(user);

        // The display name is a claim inside the cookie. The cookie is not updated automatically:
        // re-issue it, otherwise the navigation bar would show the old name until the next sign-in.
        await signInManager.RefreshSignInAsync(user);

        TempData.SetStatus("Your profile was updated.");
        return RedirectToPage();
    }

    private async Task LoadAsync(ApplicationUser user)
    {
        Email = user.Email ?? string.Empty;
        UserRoles = (await userManager.GetRolesAsync(user)).ToList();
    }
}
