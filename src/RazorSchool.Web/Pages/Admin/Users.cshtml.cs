using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Models;
using RazorSchool.Web.Security;

namespace RazorSchool.Web.Pages.Admin;

public sealed record UserRow(string Id, string Email, string DisplayName, DateTime RegisteredAtUtc, bool IsAdmin, bool IsLockedOut);

/// <summary>
/// Protected twice: by the /Admin folder convention AND by this attribute. Both must pass.
/// The attribute documents the intent right where a reader looks, and keeps the page safe if it is ever moved.
/// </summary>
[Authorize(Roles = Roles.Admin)]
public sealed class UsersModel(UserManager<ApplicationUser> userManager, TimeProvider clock) : PageModel
{
    public IReadOnlyList<UserRow> Users { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var admins = (await userManager.GetUsersInRoleAsync(Roles.Admin)).Select(u => u.Id).ToHashSet();
        var now = clock.GetUtcNow();

        Users = (await userManager.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync(cancellationToken))
            .Select(u => new UserRow(
                u.Id,
                u.Email ?? string.Empty,
                u.DisplayName,
                u.RegisteredAtUtc,
                admins.Contains(u.Id),
                u.LockoutEnd > now))
            .ToList();
    }

    public async Task<IActionResult> OnPostToggleAdminAsync(string id)
    {
        if (id == User.GetRequiredUserId())
        {
            TempData.SetStatus("You cannot change your own admin role.", StatusKind.Danger);
            return RedirectToPage();
        }

        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (await userManager.IsInRoleAsync(user, Roles.Admin))
        {
            await userManager.RemoveFromRoleAsync(user, Roles.Admin);
            TempData.SetStatus($"{user.DisplayName} is no longer an admin.", StatusKind.Warning);
        }
        else
        {
            await userManager.AddToRoleAsync(user, Roles.Admin);
            TempData.SetStatus($"{user.DisplayName} is now an admin (after their next sign-in).");
        }

        return RedirectToPage();
    }
}
