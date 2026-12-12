using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Services.Courses;

namespace RazorSchool.Web.Pages.Admin.Courses;

public sealed class EditModel(ICourseService courses) : PageModel
{
    /// <summary>Bound from the route ({id:int}); SupportsGet so it is also set on GET.</summary>
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public CourseInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var course = await courses.FindAsync(Id, cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        Input = CourseInput.FromEntity(course);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await courses.UpdateAsync(Id, Input, cancellationToken);
        switch (result.Status)
        {
            case SaveStatus.NotFound:
                return NotFound();
            case SaveStatus.DuplicateTitle:
                ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.Title)}", "Another course already has this title.");
                return Page();
            default:
                TempData.SetStatus($"Course '{Input.Title}' was saved.");
                return RedirectToPage("Index");
        }
    }
}
