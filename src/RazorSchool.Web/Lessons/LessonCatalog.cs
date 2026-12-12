namespace RazorSchool.Web.Lessons;

public enum LessonAccess
{
    Public,
    Members,
    Admin,
}

/// <param name="PagePath">The Razor Page that teaches the lesson, e.g. "/Forms/Contact".</param>
/// <param name="RelatedPages">Other pages that belong to the lesson (they show the same lesson pager).</param>
public sealed record Lesson(
    int Number,
    string Section,
    string Title,
    string PagePath,
    string Summary,
    string Icon,
    LessonAccess Access = LessonAccess.Public,
    params string[] RelatedPages)
{
    public bool Covers(string pagePath) =>
        string.Equals(PagePath, pagePath, StringComparison.OrdinalIgnoreCase) ||
        RelatedPages.Contains(pagePath, StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// The table of contents of the tutorial. The navigation bar, the home page,
/// the lesson pager and the tests all read from this single list.
/// </summary>
public static class LessonCatalog
{
    public const string Fundamentals = "Fundamentals";
    public const string FormsAndData = "Forms & data";
    public const string Services = "Services";
    public const string Security = "Security";
    public const string Dynamic = "Dynamic content";
    public const string Quality = "Quality";

    public static IReadOnlyList<Lesson> All { get; } =
    [
        new(1, Fundamentals, "Program.cs & the pipeline", "/Basics/Startup",
            "How the app starts: service registration, middleware order and endpoints.", "play-circle"),
        new(2, Fundamentals, "Razor syntax", "/Basics/RazorSyntax",
            "Mixing C# and HTML: expressions, code blocks, loops and HTML encoding.", "code-slash"),
        new(3, Fundamentals, "Page models, handlers & routing", "/Basics/PageHandlers",
            "OnGet/OnPost, named handlers, route templates and action results.", "signpost-split"),
        new(4, Fundamentals, "Layouts, partials & view components", "/Basics/Layouts",
            "Sharing markup: _Layout, sections, partial views and view components.", "layout-text-window"),
        new(5, Fundamentals, "Tag helpers", "/Basics/TagHelpers",
            "Built-in tag helpers and how to write your own.", "tags"),
        new(6, Fundamentals, "Error handling", "/Basics/Errors",
            "Exception handler, status code pages and friendly error screens.", "exclamation-triangle",
            LessonAccess.Public, "/Error", "/StatusCode"),

        new(7, FormsAndData, "Forms & validation", "/Forms/Contact",
            "Model binding, data annotations, client + server validation and Post/Redirect/Get.", "envelope"),
        new(8, FormsAndData, "Input controls & model binding", "/Forms/InputControls",
            "Selects, radios, check boxes, dates and collections bound to C# properties.", "ui-checks"),
        new(9, FormsAndData, "EF Core: querying data", "/Courses/Index",
            "DbContext, LINQ, projections, searching, sorting and paging with SQLite.", "database",
            LessonAccess.Public, "/Courses/Details"),
        new(10, FormsAndData, "EF Core: create, edit, delete", "/Admin/Courses/Index",
            "A complete CRUD screen set with change tracking and validation.", "pencil-square",
            LessonAccess.Admin, "/Admin/Courses/Create", "/Admin/Courses/Edit", "/Admin/Courses/Delete"),

        new(11, Services, "Dependency injection", "/Services/DependencyInjection",
            "Service lifetimes, constructor injection, @inject, keyed services and options.", "diagram-3"),
        new(12, Services, "Logging & tracing", "/Services/Diagnostics",
            "Structured logging, OpenTelemetry spans and following one request end to end.", "activity"),

        new(13, Security, "Authentication", "/Account/Register",
            "ASP.NET Core Identity: register, sign in, sign out and the auth cookie.", "person-plus",
            LessonAccess.Public, "/Account/Login", "/Account/AccessDenied"),
        new(14, Security, "Authorization", "/Security/Authorization",
            "Folder conventions, roles, policies and resource-based checks.", "shield-lock"),
        new(15, Security, "Private pages", "/Members/Index",
            "A members-only area: profile, claims and my courses.", "person-badge",
            LessonAccess.Members, "/Members/Profile", "/Members/MyCourses"),
        new(16, Security, "File uploads", "/Members/Files/Index",
            "IFormFile, size limits, allow-lists, file signatures and protected downloads.", "cloud-arrow-up",
            LessonAccess.Members),
        new(17, Security, "Admin area", "/Admin/Index",
            "Role-protected pages: dashboard, users and contact messages.", "speedometer2",
            LessonAccess.Admin, "/Admin/Users", "/Admin/Messages"),

        new(18, Dynamic, "Dynamic content with fetch()", "/Dynamic/Index",
            "Partial page updates, JSON handlers, view components over AJAX and anti-forgery.", "lightning-charge"),

        new(19, Quality, "Testing", "/Testing/Index",
            "Unit tests and integration tests with xUnit, browser tests with Playwright.", "check2-circle"),
    ];

    public static IEnumerable<IGrouping<string, Lesson>> BySection() =>
        All.GroupBy(lesson => lesson.Section);

    public static Lesson? FindByPage(string? pagePath) =>
        pagePath is null ? null : All.FirstOrDefault(lesson => lesson.Covers(pagePath));

    public static Lesson? Previous(Lesson lesson) =>
        All.LastOrDefault(l => l.Number < lesson.Number);

    public static Lesson? Next(Lesson lesson) =>
        All.FirstOrDefault(l => l.Number > lesson.Number);
}
