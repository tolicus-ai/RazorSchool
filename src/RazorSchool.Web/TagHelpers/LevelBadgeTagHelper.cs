using Microsoft.AspNetCore.Razor.TagHelpers;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.TagHelpers;

/// <summary>
/// The smallest useful tag helper: <c>&lt;level-badge level="@course.Level" /&gt;</c>
/// becomes <c>&lt;span class="badge text-bg-success"&gt;Beginner&lt;/span&gt;</c>.
/// The color rule lives in one place instead of being repeated in every view.
/// </summary>
[HtmlTargetElement("level-badge", TagStructure = TagStructure.WithoutEndTag)]
public sealed class LevelBadgeTagHelper : TagHelper
{
    public CourseLevel Level { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", $"badge {CssClassFor(Level)}");
        output.Content.Append(Level.ToString());
    }

    public static string CssClassFor(CourseLevel level) => level switch
    {
        CourseLevel.Beginner => "text-bg-success",
        CourseLevel.Intermediate => "text-bg-primary",
        CourseLevel.Advanced => "text-bg-danger",
        _ => "text-bg-secondary",
    };
}
