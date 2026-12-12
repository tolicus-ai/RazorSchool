using RazorSchool.Web.Lessons;

namespace RazorSchool.Tests.Unit;

public sealed class LessonCatalogTests
{
    [Fact]
    public void Lessons_are_numbered_from_one_without_gaps() =>
        Assert.Equal(Enumerable.Range(1, LessonCatalog.All.Count), LessonCatalog.All.Select(l => l.Number));

    [Fact]
    public void Every_page_belongs_to_at_most_one_lesson()
    {
        var pages = LessonCatalog.All.SelectMany(l => l.RelatedPages.Prepend(l.PagePath)).ToList();

        Assert.Equal(pages.Count, pages.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Previous_and_next_walk_the_list()
    {
        var first = LessonCatalog.All[0];
        var last = LessonCatalog.All[^1];

        Assert.Null(LessonCatalog.Previous(first));
        Assert.Equal(2, LessonCatalog.Next(first)!.Number);
        Assert.Null(LessonCatalog.Next(last));
        Assert.Equal(last.Number - 1, LessonCatalog.Previous(last)!.Number);
    }

    [Theory]
    [InlineData("/Forms/Contact", 7)]
    [InlineData("/forms/contact", 7)] // case-insensitive, like routing
    [InlineData("/Courses/Details", 9)] // a related page
    [InlineData("/Admin/Courses/Edit", 10)]
    public void FindByPage_finds_the_lesson(string page, int expected) =>
        Assert.Equal(expected, LessonCatalog.FindByPage(page)!.Number);

    [Fact]
    public void FindByPage_returns_null_for_unknown_pages()
    {
        Assert.Null(LessonCatalog.FindByPage("/Nope"));
        Assert.Null(LessonCatalog.FindByPage(null));
    }

    [Fact]
    public void Protected_lessons_live_in_protected_folders()
    {
        foreach (var lesson in LessonCatalog.All)
        {
            var expected = lesson.PagePath switch
            {
                var p when p.StartsWith("/Admin/", StringComparison.Ordinal) => LessonAccess.Admin,
                var p when p.StartsWith("/Members/", StringComparison.Ordinal) => LessonAccess.Members,
                _ => LessonAccess.Public,
            };
            Assert.Equal(expected, lesson.Access);
        }
    }
}

public sealed class SourceCodeProviderTests
{
    private readonly EmbeddedSourceCodeProvider _provider = new();

    [Theory]
    [InlineData("Program.cs", "WebApplication.CreateBuilder")]
    [InlineData("Pages/Forms/Contact.cshtml", "@page")]
    [InlineData("/Pages/Forms/Contact.cshtml.cs", "class ContactModel")] // leading slash is fine
    [InlineData(@"Services\Courses\CourseService.cs", "class CourseService")] // so are backslashes
    [InlineData("libman.json", "bootstrap@")]
    public void Embedded_sources_can_be_read(string path, string expectedText)
    {
        Assert.True(_provider.TryGetSource(path, out var source));
        Assert.Contains(expectedText, source);
    }

    [Theory]
    [InlineData("../../appsettings.json")]
    [InlineData("appsettings.Development.json")] // configuration is never embedded
    [InlineData("C:/Windows/win.ini")]
    [InlineData("bin/Debug/RazorSchool.Web.dll")]
    public void Anything_else_is_not_found(string path) =>
        Assert.False(_provider.TryGetSource(path, out _));

    [Fact]
    public void Every_source_view_in_the_pages_points_to_an_embedded_file()
    {
        // Scan all embedded .cshtml files for <source-view path="..."> and check each target exists.
        var missing = new List<string>();
        foreach (var page in _provider.Paths.Where(p => p.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase)))
        {
            _provider.TryGetSource(page, out var markup);
            foreach (System.Text.RegularExpressions.Match match in
                     System.Text.RegularExpressions.Regex.Matches(markup!, "<source-view path=\"(?<path>[^\"]+)\""))
            {
                var target = match.Groups["path"].Value;
                if (!_provider.TryGetSource(target, out _))
                {
                    missing.Add($"{page} -> {target}");
                }
            }
        }

        Assert.Empty(missing);
    }
}
