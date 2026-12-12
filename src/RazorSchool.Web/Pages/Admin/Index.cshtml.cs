using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Models;
using RazorSchool.Web.Services.Contact;

namespace RazorSchool.Web.Pages.Admin;

/// <summary>Protected by AuthorizeFolder("/Admin", Policies.AdminOnly): only the Admin role gets here.</summary>
public sealed class IndexModel(IContactService contacts) : PageModel
{
    public IReadOnlyList<ContactMessage> LatestMessages { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        LatestMessages = await contacts.ListRecentAsync(5, cancellationToken);
}
