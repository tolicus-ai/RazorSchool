using Microsoft.AspNetCore.Razor.TagHelpers;
using RazorSchool.Web.Lessons;

namespace RazorSchool.Web.TagHelpers;

/// <summary>
/// Shows a source file of this project in a collapsible, syntax-highlighted block:
/// <code>&lt;source-view path="Pages/Forms/Contact.cshtml.cs" /&gt;</code>
/// Tag helpers are created by the DI container, so they can take services in their constructor.
/// </summary>
[HtmlTargetElement("source-view", TagStructure = TagStructure.WithoutEndTag)]
public sealed class SourceViewTagHelper(ISourceCodeProvider sources) : TagHelper
{
    /// <summary>Path relative to the web project, e.g. "Program.cs".</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>Render the block expanded instead of collapsed.</summary>
    public bool Open { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagMode = TagMode.StartTagAndEndTag;

        if (!sources.TryGetSource(Path, out var source))
        {
            output.TagName = "div";
            output.Attributes.SetAttribute("class", "alert alert-warning");
            output.Content.Append($"Source file not found: {Path}");
            return;
        }

        output.TagName = "details";
        output.Attributes.SetAttribute("class", "source-view mb-3");
        if (Open)
        {
            output.Attributes.SetAttribute("open", "open");
        }

        output.Content
            .AppendHtml("<summary><i class=\"bi bi-file-earmark-code me-2\" aria-hidden=\"true\"></i><code>")
            .Append(Path)
            .AppendHtml($"</code></summary><pre class=\"mb-0\"><code class=\"language-{LanguageFor(Path)}\">")
            .Append(source) // encoded, so the code is displayed rather than executed
            .AppendHtml("</code></pre>");
    }

    internal static string LanguageFor(string path) => System.IO.Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".cs" => "csharp",
        ".json" => "json",
        ".js" => "javascript",
        ".css" => "css",
        _ => "xml", // .cshtml: highlight the HTML part
    };
}
