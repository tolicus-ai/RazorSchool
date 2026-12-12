using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace RazorSchool.Web.Pages;

/// <summary>
/// Target of <c>app.UseStatusCodePagesWithReExecute("/StatusCode", "?code={0}")</c>.
/// When a response finishes with an error status and no body (for example <c>return NotFound();</c>),
/// the middleware re-executes the request here. The status code stays the same (404 stays 404).
/// </summary>
[IgnoreAntiforgeryToken]
public sealed class StatusCodeModel : PageModel
{
    public int Code { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public string? OriginalPath { get; private set; }

    public void OnGet(int? code) => Load(code);

    public void OnPost(int? code) => Load(code);

    private void Load(int? code)
    {
        Code = code ?? Response.StatusCode;
        Title = ReasonPhrases.GetReasonPhrase(Code) is { Length: > 0 } phrase ? phrase : "Error";
        Description = Code switch
        {
            404 => "We could not find the page you asked for. Check the address, or use the menu to find your way.",
            403 => "You do not have permission to see this page.",
            418 => "The server refuses to brew coffee because it is, permanently, a teapot.",
            >= 500 => "The server could not complete the request.",
            _ => "The request could not be completed.",
        };

        var reExecute = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
        OriginalPath = reExecute is null ? null : reExecute.OriginalPathBase + reExecute.OriginalPath;
    }
}
