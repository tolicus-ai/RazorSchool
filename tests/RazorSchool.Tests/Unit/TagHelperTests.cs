using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Razor.TagHelpers;
using RazorSchool.Web.Lessons;
using RazorSchool.Web.Models;
using RazorSchool.Web.TagHelpers;

namespace RazorSchool.Tests.Unit;

/// <summary>Tag helpers are plain classes: run Process() and look at the HTML they produce.</summary>
public sealed class TagHelperTests
{
    private static string Render(TagHelper helper, string tagName, string childContent = "")
    {
        var context = new TagHelperContext(tagName, [], new Dictionary<object, object>(), Guid.NewGuid().ToString());
        var output = new TagHelperOutput(tagName, [], (_, _) =>
            Task.FromResult<TagHelperContent>(new DefaultTagHelperContent().SetHtmlContent(childContent)));
        output.Content.SetHtmlContent(childContent);

        helper.Process(context, output);

        using var writer = new StringWriter();
        output.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }

    [Theory]
    [InlineData(CourseLevel.Beginner, "text-bg-success")]
    [InlineData(CourseLevel.Intermediate, "text-bg-primary")]
    [InlineData(CourseLevel.Advanced, "text-bg-danger")]
    public void LevelBadge_renders_a_colored_span(CourseLevel level, string cssClass)
    {
        var html = Render(new LevelBadgeTagHelper { Level = level }, "level-badge");

        Assert.Equal($"<span class=\"badge {cssClass}\">{level}</span>", html);
    }

    [Fact]
    public void Explain_wraps_content_in_a_card_and_encodes_the_title()
    {
        var html = Render(new ExplainTagHelper { Title = "<b>Tip</b>", Icon = "star", Variant = "warning" }, "explain", "<p>Body</p>");

        Assert.StartsWith("<section class=\"explain card border-warning mb-4\">", html);
        Assert.Contains("bi-star", html);
        Assert.Contains("&lt;b&gt;Tip&lt;/b&gt;", html); // the title is text, never markup
        Assert.Contains("<p>Body</p>", html);
        Assert.EndsWith("</div></section>", html);
    }

    [Fact]
    public void SourceView_shows_encoded_source()
    {
        var helper = new SourceViewTagHelper(new EmbeddedSourceCodeProvider()) { Path = "Pages/Shared/_StatusMessage.cshtml", Open = true };

        var html = Render(helper, "source-view");

        Assert.StartsWith("<details class=\"source-view mb-3\" open=\"open\">", html);
        Assert.Contains("language-xml", html);
        Assert.Contains("&lt;div class=", html); // markup from the file is encoded
    }

    [Fact]
    public void SourceView_reports_unknown_files()
    {
        var helper = new SourceViewTagHelper(new EmbeddedSourceCodeProvider()) { Path = "Nope.cs" };

        var html = Render(helper, "source-view");

        Assert.Equal("<div class=\"alert alert-warning\">Source file not found: Nope.cs</div>", html);
    }

    [Theory]
    [InlineData("Program.cs", "csharp")]
    [InlineData("Pages/Index.cshtml", "xml")]
    [InlineData("libman.json", "json")]
    [InlineData("wwwroot/js/site.js", "javascript")]
    public void SourceView_picks_a_highlighting_language(string path, string language) =>
        Assert.Equal(language, SourceViewTagHelper.LanguageFor(path));
}
