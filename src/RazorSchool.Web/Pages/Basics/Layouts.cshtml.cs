using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Services.Courses;

namespace RazorSchool.Web.Pages.Basics;

public sealed class LayoutsModel(ICourseService courses) : PageModel
{
    public IReadOnlyList<CourseListItem> FeaturedCourses { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var newest = await courses.SearchAsync(new CourseQuery { Sort = CourseSort.Newest, PageSize = 3 }, cancellationToken);
        FeaturedCourses = newest.Items;
    }
}
