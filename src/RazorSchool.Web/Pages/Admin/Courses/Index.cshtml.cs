using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Services;
using RazorSchool.Web.Services.Courses;

namespace RazorSchool.Web.Pages.Admin.Courses;

/// <summary>
/// No [Authorize] attribute here: the folder convention AuthorizeFolder("/Admin", Policies.AdminOnly)
/// in ServiceRegistration.cs protects every page under Pages/Admin.
/// </summary>
public sealed class IndexModel(ICourseService courses) : PageModel
{
    private const int PageSize = 10;

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public PagedResult<CourseListItem> Results { get; private set; } = new([], 1, PageSize, 0);

    public PagerModel Pager => new(Results.Page, Results.TotalPages, "/Admin/Courses/Index",
        new Dictionary<string, string?> { ["search"] = Search });

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Results = await courses.SearchAsync(
            new CourseQuery { Search = Search, Page = PageNumber, PageSize = PageSize, IncludeUnpublished = true },
            cancellationToken);
    }
}
