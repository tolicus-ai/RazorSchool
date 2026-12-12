using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace RazorSchool.Web.Pages;

/// <summary>
/// Shown by <c>app.UseExceptionHandler("/Error")</c> when an unhandled exception occurs
/// (outside Development). The middleware re-executes the request against this page.
/// </summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken] // the failed request may have been a POST
public sealed class ErrorModel : PageModel
{
    public string? TraceId { get; private set; }

    public string? OriginalPath { get; private set; }

    public void OnGet() => Load();

    public void OnPost() => Load();

    private void Load()
    {
        TraceId = Activity.Current?.TraceId.ToHexString() ?? HttpContext.TraceIdentifier;

        // The original path is available, the exception too. Never show exception details
        // to users in production: they can leak secrets. Log them instead (the middleware does).
        OriginalPath = HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path;
    }
}
