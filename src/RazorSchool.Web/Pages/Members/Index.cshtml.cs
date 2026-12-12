using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Security;
using RazorSchool.Web.Services.Enrollments;
using RazorSchool.Web.Services.Files;

namespace RazorSchool.Web.Pages.Members;

/// <summary>
/// Look: no [Authorize] attribute. The whole /Members folder is protected by the convention
/// options.Conventions.AuthorizeFolder("/Members", Policies.Members), so by the time this code runs
/// User is guaranteed to be signed in.
/// </summary>
public sealed class IndexModel(IEnrollmentService enrollments, IFileService files) : PageModel
{
    public string DisplayName { get; private set; } = string.Empty;

    public DateTime? MemberSinceUtc { get; private set; }

    public int CourseCount { get; private set; }

    public int FileCount { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();

        // Read straight from the claims in the cookie: no database query needed.
        DisplayName = User.GetDisplayName();
        if (DateTime.TryParse(User.FindFirst(AppClaimTypes.MemberSince)?.Value, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var since))
        {
            MemberSinceUtc = since;
        }

        CourseCount = (await enrollments.ListForUserAsync(userId, cancellationToken)).Count;
        FileCount = (await files.ListAsync(userId, cancellationToken)).Count;
    }
}
