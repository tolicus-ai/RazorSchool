using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Security;
using RazorSchool.Web.Services.Enrollments;

namespace RazorSchool.Web.Pages.Members;

public sealed class MyCoursesModel(IEnrollmentService enrollments) : PageModel
{
    public IReadOnlyList<MyCourse> Courses { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Courses = await enrollments.ListForUserAsync(User.GetRequiredUserId(), cancellationToken);

    public async Task<IActionResult> OnPostLeaveAsync(int courseId, CancellationToken cancellationToken)
    {
        // The user id comes from the cookie, never from the form: users can only leave their own courses.
        await enrollments.UnenrollAsync(courseId, User.GetRequiredUserId(), cancellationToken);
        TempData.SetStatus("You left the course.", StatusKind.Info);
        return RedirectToPage();
    }
}
