using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Services.Courses;
using RazorSchool.Web.Services.Stats;

namespace RazorSchool.Web.Pages.Dynamic;

public sealed record EchoRequest(string? Message);

/// <summary>
/// Handlers called from JavaScript with fetch(). They return fragments of HTML or JSON
/// instead of a whole page, so the browser can update part of the screen.
/// </summary>
public sealed class IndexModel(ICourseService courses, ISiteStatsService stats, TimeProvider clock) : PageModel
{
    public const int MaxSearchResults = 6;

    public void OnGet()
    {
    }

    /// <summary>GET ?handler=Search&amp;term=... returns rendered HTML from a partial view.</summary>
    public async Task<PartialViewResult> OnGetSearchAsync(string? term, CancellationToken cancellationToken)
    {
        var results = await courses.SearchAsync(
            new CourseQuery { Search = term, PageSize = MaxSearchResults },
            cancellationToken);

        return Partial("_CourseSearchResults", results);
    }

    /// <summary>GET ?handler=Stats returns JSON; the browser renders it.</summary>
    public async Task<JsonResult> OnGetStatsAsync(CancellationToken cancellationToken) =>
        new(await stats.GetAsync(cancellationToken));

    /// <summary>GET ?handler=StatsWidget re-renders the SiteStats view component on its own.</summary>
    public ViewComponentResult OnGetStatsWidget() => ViewComponent("SiteStats");

    /// <summary>
    /// POST ?handler=Echo with a JSON body. Razor Pages validates the anti-forgery token on every POST,
    /// so the script must send it in the "RequestVerificationToken" header.
    /// </summary>
    public IActionResult OnPostEcho([FromBody] EchoRequest request)
    {
        var message = (request.Message ?? string.Empty).Trim();
        if (message.Length is 0 or > 200)
        {
            return BadRequest(new { error = "Send a message of 1 to 200 characters." });
        }

        return new JsonResult(new
        {
            original = message,
            shouted = message.ToUpperInvariant(),
            length = message.Length,
            receivedAtUtc = clock.GetUtcNow(),
        });
    }
}
