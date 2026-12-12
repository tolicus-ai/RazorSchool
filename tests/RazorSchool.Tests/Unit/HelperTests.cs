using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Services;

namespace RazorSchool.Tests.Unit;

public sealed class LikePatternTests
{
    [Theory]
    [InlineData("razor", "%razor%")]
    [InlineData("100%", @"%100\%%")]
    [InlineData("snake_case", @"%snake\_case%")]
    [InlineData(@"back\slash", @"%back\\slash%")]
    public void Contains_escapes_wildcards(string term, string expected) =>
        Assert.Equal(expected, LikePattern.Contains(term));
}

public sealed class PagingTests
{
    [Theory]
    [InlineData(1, 6, 20, 1, 6)]
    [InlineData(0, 6, 20, 1, 6)] // page below 1
    [InlineData(99, 6, 20, 4, 6)] // page beyond the last one
    [InlineData(1, 0, 20, 1, Paging.DefaultPageSize)] // nonsense page size
    [InlineData(1, 1000, 20, 1, Paging.DefaultPageSize)] // too large page size
    [InlineData(5, 6, 0, 1, 6)] // empty result
    public void Normalize_clamps_values(int page, int size, int total, int expectedPage, int expectedSize) =>
        Assert.Equal((expectedPage, expectedSize), Paging.Normalize(page, size, total));

    [Fact]
    public void PagedResult_computes_pager_values()
    {
        var result = new PagedResult<int>([7, 8, 9], Page: 3, PageSize: 3, TotalCount: 9);

        Assert.Equal(3, result.TotalPages);
        Assert.True(result.HasPrevious);
        Assert.False(result.HasNext);
        Assert.Equal(7, result.FirstItemNumber);
        Assert.Equal(9, result.LastItemNumber);
    }

    [Fact]
    public void Empty_PagedResult_has_one_page_and_no_numbers()
    {
        var result = new PagedResult<int>([], 1, 6, 0);

        Assert.Equal(1, result.TotalPages);
        Assert.Equal(0, result.FirstItemNumber);
        Assert.Equal(0, result.LastItemNumber);
    }

    [Fact]
    public void PagerModel_keeps_filters_and_uses_pageNumber()
    {
        var pager = new PagerModel(1, 3, "/Courses/Index", new Dictionary<string, string?> { ["search"] = "razor", ["level"] = null });

        var route = pager.RouteFor(2);

        Assert.Equal("razor", route["search"]);
        Assert.Equal("2", route["pageNumber"]);
        Assert.False(route.ContainsKey("level")); // empty values are left out of the URL
        Assert.False(route.ContainsKey("page")); // reserved by Razor Pages
    }
}

public sealed class StatusMessageTests
{
    private sealed class InMemoryTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }

    [Fact]
    public void A_status_message_round_trips_through_TempData()
    {
        var tempData = new TempDataDictionary(new DefaultHttpContext(), new InMemoryTempDataProvider());

        tempData.SetStatus("Saved!", StatusKind.Warning);
        var status = tempData.TakeStatus();

        Assert.Equal<(string, StatusKind)?>(("Saved!", StatusKind.Warning), status);
    }

    [Fact]
    public void No_message_returns_null()
    {
        var tempData = new TempDataDictionary(new DefaultHttpContext(), new InMemoryTempDataProvider());

        Assert.Null(tempData.TakeStatus());
    }
}
