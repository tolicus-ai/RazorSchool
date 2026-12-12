using System.Globalization;

namespace RazorSchool.Web.Infrastructure;

/// <summary>The model of the shared _Pager partial.</summary>
public sealed record PagerModel(int Page, int TotalPages, string PagePath, IReadOnlyDictionary<string, string?> RouteValues)
{
    /// <summary>The route values of the current page with only the page number changed.</summary>
    public Dictionary<string, string> RouteFor(int page)
    {
        var values = RouteValues
            .Where(pair => !string.IsNullOrEmpty(pair.Value))
            .ToDictionary(pair => pair.Key, pair => pair.Value!);
        // Not "page": in Razor Pages that route value name is reserved for the page path itself.
        values["pageNumber"] = page.ToString(CultureInfo.InvariantCulture);
        return values;
    }
}
