using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Models;
using RazorSchool.Web.Security;
using RazorSchool.Web.Services.Courses;
using RazorSchool.Web.Services.Enrollments;

namespace RazorSchool.Web.Pages.Courses;

/// <summary>
/// Route: <c>@page "{id:int}"</c>, so the URL is /Courses/Details/5 and "id" binds to the handler parameter.
/// The page is public, but enrolling requires a signed-in user.
/// </summary>
public sealed class DetailsModel(ICourseService courses, IEnrollmentService enrollments) : PageModel
{
    public Course Course { get; private set; } = default!;

    public bool IsEnrolled { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var course = await courses.FindAsync(id, cancellationToken);
        if (course is null || (!course.IsPublished && !User.IsInRole(Roles.Admin)))
        {
            return NotFound();
        }

        Course = course;
        IsEnrolled = User.IsSignedIn() &&
                     await enrollments.IsEnrolledAsync(id, User.GetRequiredUserId(), cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostEnrollAsync(int id, CancellationToken cancellationToken)
    {
        // [Authorize] cannot be put on a single handler in Razor Pages (only on the whole page),
        // so we check here. Challenge() sends anonymous users to the login page. RedirectUri is the
        // page to return to afterwards: the details page (a GET), not this POST handler.
        if (!User.IsSignedIn())
        {
            return ChallengeAndReturnHere(id);
        }

        var result = await enrollments.EnrollAsync(id, User.GetRequiredUserId(), cancellationToken);
        switch (result)
        {
            case EnrollmentResult.CourseNotFound:
                return NotFound();
            case EnrollmentResult.AlreadyEnrolled:
                TempData.SetStatus("You are already enrolled in this course.", StatusKind.Info);
                break;
            default:
                TempData.SetStatus("You are enrolled! Find the course under My courses.");
                break;
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostLeaveAsync(int id, CancellationToken cancellationToken)
    {
        if (!User.IsSignedIn())
        {
            return ChallengeAndReturnHere(id);
        }

        await enrollments.UnenrollAsync(id, User.GetRequiredUserId(), cancellationToken);
        TempData.SetStatus("You left the course.", StatusKind.Info);
        return RedirectToPage(new { id });
    }

    private ChallengeResult ChallengeAndReturnHere(int id) =>
        Challenge(new AuthenticationProperties { RedirectUri = Url.Page("/Courses/Details", new { id }) });
}