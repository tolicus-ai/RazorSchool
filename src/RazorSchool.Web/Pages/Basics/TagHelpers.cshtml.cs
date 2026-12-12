using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Pages.Basics;

public sealed class TagHelpersModel(TimeProvider clock) : PageModel
{
    public DateTimeOffset RenderedAt { get; private set; }

    public IReadOnlyList<CourseLevel> Levels { get; } = Enum.GetValues<CourseLevel>();

    public void OnGet() => RenderedAt = clock.GetUtcNow();
}
