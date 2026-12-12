using Microsoft.AspNetCore.Mvc;
using RazorSchool.Web.Services.Stats;

namespace RazorSchool.Web.ViewComponents;

/// <summary>
/// An asynchronous view component with an injected service.
/// Invoke it with <c>&lt;vc:site-stats /&gt;</c> or <c>await Component.InvokeAsync("SiteStats")</c>,
/// or return it from a page handler (<c>ViewComponent("SiteStats")</c>) to refresh it with AJAX.
/// </summary>
public sealed class SiteStatsViewComponent(ISiteStatsService stats) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var model = await stats.GetAsync(HttpContext.RequestAborted);
        return View(model);
    }
}
