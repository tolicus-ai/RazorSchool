using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Models;
using RazorSchool.Web.Security;
using RazorSchool.Web.Services;
using RazorSchool.Web.Services.Courses;

namespace RazorSchool.Web.Pages.Courses;

/// <summary>
/// The public catalog. Search, filter, sort and page number all come from the query string,
/// so every result page has its own URL that can be bookmarked or shared.
/// </summary>
public sealed class IndexModel(ICourseService courses) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public CourseLevel? Level { get; set; }

    [BindProperty(SupportsGet = true)]
    public CourseSort Sort { get; set; } = CourseSort.Title;

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public PagedResult<CourseListItem> Results { get; private set; } = new([], 1, Paging.DefaultPageSize, 0);

    /// <summary>The SQL that EF Core generated for this page of results.</summary>
    public string Sql { get; private set; } = string.Empty;

    public PagerModel Pager => new(Results.Page, Results.TotalPages, "/Courses/Index", new Dictionary<string, string?>
    {
        ["search"] = Search,
        ["level"] = Level?.ToString(),
        ["sort"] = Sort == CourseSort.Title ? null : Sort.ToString(),
    });

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var query = new CourseQuery
        {
            Search = Search,
            Level = Level,
            Sort = Sort,
            Page = PageNumber,
            IncludeUnpublished = User.IsInRole(Roles.Admin),
        };

        Results = await courses.SearchAsync(query, cancellationToken);
        Sql = courses.GetSearchSql(query with { Page = Results.Page });
    }
}
