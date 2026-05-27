using IologyDemo.Application.Common.Models;

namespace IologyDemo.Application.Tests.Common.Models;

public sealed class PagedResultTests
{
    [Theory]
    [InlineData(0, 10, 0)]      // No data at all → 0 pages
    [InlineData(10, 10, 1)]     // Exactly one full page
    [InlineData(25, 10, 3)]     // Partial final page
    [InlineData(30, 10, 3)]     // Exact multiple
    [InlineData(1, 10, 1)]      // Single item
    public void TotalPages_is_ceiling_of_total_over_page_size(long total, int pageSize, int expected)
    {
        PagedResult<int> result = new([], Page: 1, PageSize: pageSize, TotalCount: total);

        result.TotalPages.Should().Be(expected);
    }

    [Fact]
    public void TotalPages_returns_zero_when_page_size_is_zero_to_avoid_divide_by_zero()
    {
        PagedResult<int> result = new([], Page: 1, PageSize: 0, TotalCount: 100);

        result.TotalPages.Should().Be(0);
    }

    [Theory]
    [InlineData(1, 10, 25, true)]   // Page 1 of 3 → has next
    [InlineData(2, 10, 25, true)]   // Page 2 of 3 → has next
    [InlineData(3, 10, 25, false)]  // Page 3 of 3 → no next
    [InlineData(4, 10, 25, false)]  // Page beyond range → no next
    [InlineData(1, 10, 0, false)]   // No data → no next
    public void HasNext_is_true_only_when_more_pages_remain(
        int page, int pageSize, long total, bool expected)
    {
        PagedResult<int> result = new([], Page: page, PageSize: pageSize, TotalCount: total);

        result.HasNext.Should().Be(expected);
    }

    [Theory]
    [InlineData(1, false)]   // First page → no previous
    [InlineData(2, true)]    // Page 2 → has previous
    [InlineData(0, false)]   // Invalid page index → no previous
    public void HasPrevious_is_true_only_when_page_index_above_one(int page, bool expected)
    {
        PagedResult<int> result = new([], Page: page, PageSize: 10, TotalCount: 100);

        result.HasPrevious.Should().Be(expected);
    }
}
