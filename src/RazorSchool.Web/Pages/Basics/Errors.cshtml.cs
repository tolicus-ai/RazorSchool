using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace RazorSchool.Web.Pages.Basics;

public sealed class ErrorsModel(IWebHostEnvironment environment) : PageModel
{
    public bool IsDevelopment => environment.IsDevelopment();

    public void OnGet()
    {
    }

    /// <summary>Throws on purpose to show what the exception handler does.</summary>
    public IActionResult OnPostThrow() =>
        throw new InvalidOperationException("This exception was thrown on purpose by the Error handling lesson.");

    /// <summary>Returns an empty response with the requested status code; status code pages fill it in.</summary>
    public IActionResult OnGetStatus(int code) =>
        code is >= 400 and <= 599 ? StatusCode(code) : BadRequest();
}
