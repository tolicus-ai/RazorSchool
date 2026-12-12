using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Services.Courses;

namespace RazorSchool.Web.Pages.Admin.Courses;

public sealed class CreateModel(ICourseService courses) : PageModel
{
    [BindProperty]
    public CourseInput Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await courses.CreateAsync(Input, cancellationToken);
        if (result.Status == SaveStatus.DuplicateTitle)
        {
            // An error attached to one field shows next to that field.
            ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.Title)}", "A course with this title already exists.");
            return Page();
        }

        TempData.SetStatus($"Course '{Input.Title}' was created.");
        return RedirectToPage("Index");
    }
}
