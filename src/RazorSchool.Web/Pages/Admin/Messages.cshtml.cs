using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Models;
using RazorSchool.Web.Services.Contact;

namespace RazorSchool.Web.Pages.Admin;

public sealed class MessagesModel(IContactService contacts) : PageModel
{
    public IReadOnlyList<ContactMessage> Messages { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Messages = await contacts.ListRecentAsync(50, cancellationToken);
}
