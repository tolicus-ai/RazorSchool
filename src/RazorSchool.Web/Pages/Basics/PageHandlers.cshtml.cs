using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace RazorSchool.Web.Pages.Basics;

/// <summary>
/// Handler methods are chosen by HTTP verb and an optional handler name:
///   GET  /Basics/PageHandlers                 -> OnGet
///   POST /Basics/PageHandlers?handler=Add      -> OnPostAdd
///   GET  /Basics/PageHandlers?handler=Json     -> OnGetJson
/// The "Async" suffix is optional: OnGetAsync also answers GET.
/// </summary>
public sealed class PageHandlersModel(TimeProvider clock) : PageModel
{
    /// <summary>
    /// Bound from the route ({name?} in the @page directive) or the query string (?name=...).
    /// SupportsGet = true is required for GET requests: by default only POSTs are bound,
    /// so links cannot accidentally change your form values.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? Name { get; set; }

    /// <summary>Bound from the posted form (a hidden field).</summary>
    [BindProperty]
    public int Counter { get; set; }

    /// <summary>The order in which the page lifecycle methods ran for this request.</summary>
    public List<string> Timeline { get; } = [];

    public override void OnPageHandlerSelected(PageHandlerSelectedContext context) =>
        Timeline.Add($"OnPageHandlerSelected - chose {context.HandlerMethod?.MethodInfo.Name ?? "no handler"}");

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context) =>
        Timeline.Add("OnPageHandlerExecuting - model binding is done");

    public override void OnPageHandlerExecuted(PageHandlerExecutedContext context) =>
        Timeline.Add("OnPageHandlerExecuted - the page is about to render");

    public void OnGet() => Timeline.Add("OnGet");

    public void OnPostAdd(int amount)
    {
        Counter += amount;
        Timeline.Add($"OnPostAdd({amount})");

        // Tag helpers prefer the POSTED value stored in ModelState over the property value.
        // Remove it, or the hidden field would keep showing the old number.
        ModelState.Remove(nameof(Counter));
    }

    public void OnPostReset()
    {
        Counter = 0;
        Timeline.Add("OnPostReset");
        ModelState.Remove(nameof(Counter));
    }

    // ----- Handlers that return something other than the page -----

    public IActionResult OnGetText() =>
        Content($"Plain text from OnGetText at {clock.GetUtcNow():HH:mm:ss} UTC.", "text/plain", Encoding.UTF8);

    public IActionResult OnGetJson() =>
        new JsonResult(new { lesson = 3, handler = nameof(OnGetJson), serverTimeUtc = clock.GetUtcNow() });

    public IActionResult OnGetFile() =>
        File(Encoding.UTF8.GetBytes("Hello from a page handler!"), "text/plain", "hello.txt");

    public IActionResult OnGetRedirect() =>
        RedirectToPage("/Basics/PageHandlers", new { name = "Redirected" });

    public IActionResult OnGetMissing() => NotFound();
}
