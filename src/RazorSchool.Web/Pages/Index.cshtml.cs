using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Lessons;

namespace RazorSchool.Web.Pages;

/// <summary>
/// The page model is the C# half of a Razor Page: it prepares the data, the .cshtml file displays it.
/// </summary>
public sealed class IndexModel : PageModel
{
    public IReadOnlyList<IGrouping<string, Lesson>> Sections { get; private set; } = [];

    public void OnGet()
    {
        Sections = LessonCatalog.BySection().ToList();
    }
}
