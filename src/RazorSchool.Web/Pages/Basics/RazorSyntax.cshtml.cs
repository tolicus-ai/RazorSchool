using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Data;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Pages.Basics;

public sealed class RazorSyntaxModel(TimeProvider clock) : PageModel
{
    public DateTime Now { get; private set; }

    public IReadOnlyList<Course> Courses { get; private set; } = [];

    /// <summary>Pretend this came from a user. Razor will encode it, so it cannot run as script.</summary>
    public string UntrustedInput { get; } = "<script>alert('gotcha')</script>";

    public void OnGet()
    {
        Now = clock.GetLocalNow().DateTime;
        Courses = SampleCourses.Create(Now).Take(3).ToList();
    }

    /// <summary>
    /// The code samples displayed next to each live result. They are kept here as C# strings so the
    /// .cshtml stays readable; the live result next to each one is real Razor in RazorSyntax.cshtml.
    /// </summary>
    public static class Snippets
    {
        public const string Implicit = """
            <p>The year is @Model.Now.Year.</p>
            <p>We have @Model.Courses.Count sample courses.</p>
            """;

        public const string Explicit = """
            <p>3 x 7 = @(3 * 7)</p>
            <p>Next year: @(Model.Now.Year + 1)</p>
            <p>Generic call: @(Model.Courses.OfType<Course>().Count())</p>
            """;

        public const string CodeBlock = """
            @{
                var greeting = "Hello from a code block";
                string Shout(string text) => text.ToUpperInvariant() + "!";
            }
            <p>@greeting</p>
            <p>@Shout("local functions work too")</p>
            """;

        public const string Conditionals = """
            @if (Model.Now.Hour < 12)
            {
                <p>Good morning!</p>
            }
            else
            {
                <p>Good afternoon!</p>
            }

            @switch (Model.Now.DayOfWeek)
            {
                case DayOfWeek.Saturday:
                case DayOfWeek.Sunday:
                    <p>Weekend study session.</p>
                    break;
                default:
                    <p>A regular @Model.Now.DayOfWeek.</p>
                    break;
            }
            """;

        public const string Loops = """
            <ul>
                @foreach (var course in Model.Courses)
                {
                    <li>@course.Title (@course.DurationHours h)</li>
                }
            </ul>
            @for (var i = 1; i <= 3; i++)
            {
                <span class="badge text-bg-secondary">@i</span>
            }
            """;

        public const string Encoding = """
            <p>Encoded (safe): @Model.UntrustedInput</p>
            <p>Raw (only for HTML you trust): @Html.Raw("<strong>bold</strong>")</p>
            """;

        public const string Text = """
            @foreach (var course in Model.Courses.Take(2))
            {
                <text>Plain text for @course.Title. </text>
                @:Also plain text, until the end of the line.<br />
            }
            <p>Write an at sign with @@ and e-mails just work: info@razorschool.local</p>
            @* A Razor comment: never sent to the browser *@
            """;

        public const string Templates = """
            @{
                Func<string, object> badge = @<span class="badge text-bg-info">@item</span>;
            }
            <p>@badge("Razor") @badge("templates") @badge("are delegates")</p>
            """;
    }
}
