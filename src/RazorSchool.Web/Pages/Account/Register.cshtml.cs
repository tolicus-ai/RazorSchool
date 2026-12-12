using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Data;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Models;
using RazorSchool.Web.Security;

namespace RazorSchool.Web.Pages.Account;

public sealed class RegisterInput
{
    [Required]
    [StringLength(Limits.PersonName, MinimumLength = 2)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(Limits.Email)]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>
/// Creates an account with ASP.NET Core Identity. UserManager hashes the password
/// (PBKDF2 with a random salt): the database never contains the password itself.
/// </summary>
public sealed partial class RegisterModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    TimeProvider clock,
    ILogger<RegisterModel> logger) : PageModel
{
    [BindProperty]
    public RegisterInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            DisplayName = Input.DisplayName.Trim(),
            RegisteredAtUtc = clock.GetUtcNow().UtcDateTime,
        };

        var result = await userManager.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            // Identity explains what is wrong (duplicate e-mail, weak password, ...). Show it on the form.
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        await userManager.AddToRoleAsync(user, Roles.Member);
        LogRegistered(user.Id);

        // Issue the authentication cookie right away.
        await signInManager.SignInAsync(user, isPersistent: false);
        TempData.SetStatus($"Welcome to RazorSchool, {user.DisplayName}!");

        // LocalRedirect refuses absolute URLs to other sites (open redirect protection).
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : Url.Content("~/Members"));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "New user {UserId} registered")]
    private partial void LogRegistered(string userId);
}
