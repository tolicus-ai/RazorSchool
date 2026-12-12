using Microsoft.AspNetCore.Razor.TagHelpers;

namespace RazorSchool.Web.TagHelpers;

/// <summary>
/// Renders the "How it works" boxes used on every lesson page:
/// <code>
/// &lt;explain title="Model binding" icon="link"&gt; ...any HTML... &lt;/explain&gt;
/// </code>
/// A tag helper turns a custom element into real HTML on the server. Attributes map to
/// C# properties by name (kebab-case in HTML, PascalCase in C#).
/// </summary>
[HtmlTargetElement("explain")]
public sealed class ExplainTagHelper : TagHelper
{
    public string Title { get; set; } = "How it works";

    /// <summary>A Bootstrap Icons name, without the "bi-" prefix.</summary>
    public string Icon { get; set; } = "lightbulb";

    /// <summary>A Bootstrap theme color: info, warning, success, danger, primary, secondary.</summary>
    public string Variant { get; set; } = "info";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "section";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", $"explain card border-{Variant} mb-4");

        // Append(string) HTML-encodes the value; AppendHtml writes raw markup we control.
        output.PreContent
            .AppendHtml($"<div class=\"card-header bg-{Variant}-subtle\"><i class=\"bi bi-{Icon} me-2\" aria-hidden=\"true\"></i><strong>")
            .Append(Title)
            .AppendHtml("</strong></div><div class=\"card-body\">");

        output.PostContent.AppendHtml("</div>");
    }
}
