using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using RazorSchool.Web.Services.Files;
using RazorSchool.Web.Services.Greetings;
using RazorSchool.Web.Services.Lifetimes;

namespace RazorSchool.Web.Pages.Services;

/// <summary>
/// Constructor injection: the page model lists what it needs, the container supplies it.
/// The page never calls "new" on a service and never knows which class implements an interface.
/// </summary>
public sealed class DependencyInjectionModel(
    ITransientOperation transient,
    IScopedOperation scoped,
    ISingletonOperation singleton,
    OperationReporter reporter,
    [FromKeyedServices(GreeterKeys.Formal)] IGreeter formalGreeter,
    [FromKeyedServices(GreeterKeys.Casual)] IGreeter casualGreeter,
    IOptions<FileUploadOptions> uploadOptions) : PageModel
{
    public ITransientOperation Transient { get; } = transient;

    public IScopedOperation Scoped { get; } = scoped;

    public ISingletonOperation Singleton { get; } = singleton;

    public OperationReporter Reporter { get; } = reporter;

    public FileUploadOptions UploadOptions { get; } = uploadOptions.Value;

    [BindProperty]
    public string? Name { get; set; }

    [BindProperty]
    public string Style { get; set; } = GreeterKeys.Formal;

    public string? Greeting { get; private set; }

    public void OnGet()
    {
    }

    public void OnPostGreet()
    {
        var greeter = Style == GreeterKeys.Casual ? casualGreeter : formalGreeter;
        Greeting = greeter.Greet(string.IsNullOrWhiteSpace(Name) ? "student" : Name.Trim());
    }

    /// <summary>
    /// Services can also be injected into a single handler with [FromServices].
    /// Handy when only one handler needs something expensive.
    /// </summary>
    public IActionResult OnGetServerTime([FromServices] TimeProvider clock) =>
        Content($"Server time (UTC) from an injected TimeProvider: {clock.GetUtcNow():O}");
}
