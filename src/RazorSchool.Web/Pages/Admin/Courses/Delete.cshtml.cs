using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Models;
using RazorSchool.Web.Services.Courses;

namespace RazorSchool.Web.Pages.Admin.Courses;

public sealed class DeleteModel(ICourseService courses) : PageModel
{
    public Course Course { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var course = await courses.FindAsync(id, cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        Course = course;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        if (!await courses.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        TempData.SetStatus("The course was deleted.", StatusKind.Warning);
        return RedirectToPage("Index");
    }
}
