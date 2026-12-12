using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Services.Contact;

namespace RazorSchool.Web.Pages.Forms;

public sealed class ContactModel(IContactService contacts) : PageModel
{
    /// <summary>
    /// [BindProperty] fills this object from the posted form fields named Input.Name, Input.Email, ...
    /// It is not bound on GET requests, so the form starts empty.
    /// </summary>
    [BindProperty]
    public ContactInput Input { get; set; } = new();

    /// <summary>When true the page leaves out the validation scripts, so only the server validates.</summary>
    [BindProperty(SupportsGet = true)]
    public bool ServerOnly { get; set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        // Always validate on the server. Client-side validation is a convenience: it can be switched off or bypassed.
        if (!ModelState.IsValid)
        {
            return Page(); // redisplay the form with the posted values and the error messages
        }

        await contacts.SubmitAsync(Input, cancellationToken);

        // Post/Redirect/Get: redirect after a successful POST, so refreshing the page
        // does not send the form again. TempData carries the message across the redirect.
        TempData.SetStatus($"Thank you, {Input.Name}! Your message has been sent.");
        return RedirectToPage(new { ServerOnly });
    }
}
