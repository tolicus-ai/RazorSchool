using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using RazorSchool.Web.Data;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Pages.Account;

public sealed class LoginInput
{
    [Required]
    [EmailAddress]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Keep me signed in")]
    public bool RememberMe { get; set; }
}

public sealed partial class LoginModel(
    SignInManager<ApplicationUser> signInManager,
    IOptions<SeedOptions> seedOptions,
    ILogger<LoginModel> logger) : PageModel
{
    [BindProperty]
    public LoginInput Input { get; set; } = new();

    /// <summary>Where to go after signing in. The cookie middleware adds it when it redirects here.</summary>
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    /// <summary>Demo accounts from configuration; only shown when Seed:ShowDemoAccounts is true (Development).</summary>
    public IReadOnlyList<SeedAccount> DemoAccounts =>
        seedOptions.Value.ShowDemoAccounts ? seedOptions.Value.Accounts : [];

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // lockoutOnFailure: after 5 wrong passwords the account is locked for 5 minutes (see IdentityOptions).
        var result = await signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            LogSignedIn(Input.Email);
            return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : Url.Content("~/"));
        }

        if (result.IsLockedOut)
        {
            LogLockedOut(Input.Email);
            ModelState.AddModelError(string.Empty, "This account is locked because of too many failed attempts. Try again in a few minutes.");
            return Page();
        }

        // Same message whether the e-mail or the password is wrong: do not reveal which accounts exist.
        ModelState.AddModelError(string.Empty, "Invalid e-mail or password.");
        return Page();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User {Email} signed in")]
    private partial void LogSignedIn(string email);

    [LoggerMessage(Level = LogLevel.Warning, Message = "User {Email} is locked out")]
    private partial void LogLockedOut(string email);
}
