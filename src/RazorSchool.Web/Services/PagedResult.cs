namespace RazorSchool.Web.Services;

/// <summary>One page of a larger result set, plus what the UI needs to draw a pager.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => TotalCount == 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < TotalPages;

    /// <summary>1-based index of the first item on this page (0 when empty).</summary>
    public int FirstItemNumber => TotalCount == 0 ? 0 : ((Page - 1) * PageSize) + 1;

    public int LastItemNumber => FirstItemNumber == 0 ? 0 : FirstItemNumber + Items.Count - 1;
}

public static class Paging
{
    public const int DefaultPageSize = 6;
    public const int MaxPageSize = 50;

    /// <summary>Never trust paging values from the query string: clamp them.</summary>
    public static (int Page, int PageSize) Normalize(int page, int pageSize, int totalCount)
    {
        var size = pageSize is < 1 or > MaxPageSize ? DefaultPageSize : pageSize;
        var lastPage = Math.Max(1, (int)Math.Ceiling(totalCount / (double)size));
        return (Math.Clamp(page, 1, lastPage), size);
    }
}
