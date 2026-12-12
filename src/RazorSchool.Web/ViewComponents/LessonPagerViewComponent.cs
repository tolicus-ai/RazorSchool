using Microsoft.AspNetCore.Mvc;
using RazorSchool.Web.Lessons;

namespace RazorSchool.Web.ViewComponents;

public sealed record LessonPagerModel(Lesson Current, Lesson? Previous, Lesson? Next);

/// <summary>
/// A view component is a "mini page": a class with logic plus its own view in
/// Pages/Shared/Components/LessonPager/. The layout invokes it on every page; it works out
/// which lesson the current page belongs to and renders nothing for other pages.
/// </summary>
public sealed class LessonPagerViewComponent : ViewComponent
{
    /// <param name="header">true: the small "Lesson n" banner above the content; false: the prev/next footer.</param>
    public IViewComponentResult Invoke(bool header = false)
    {
        var pagePath = ViewContext.RouteData.Values["page"] as string;
        var lesson = LessonCatalog.FindByPage(pagePath);
        if (lesson is null)
        {
            return Content(string.Empty);
        }

        var model = new LessonPagerModel(lesson, LessonCatalog.Previous(lesson), LessonCatalog.Next(lesson));
        return View(header ? "Header" : "Default", model);
    }
}
