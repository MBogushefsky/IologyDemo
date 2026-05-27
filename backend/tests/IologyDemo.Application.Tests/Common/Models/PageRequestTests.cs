using IologyDemo.Application.Common.Models;

namespace IologyDemo.Application.Tests.Common.Models;

public sealed class PageRequestTests
{
    [Theory]
    [InlineData(1, 10, 0)]      // First page → no skip
    [InlineData(2, 10, 10)]     // Second page of 10 → skip 10
    [InlineData(5, 25, 100)]    // Fifth page of 25 → skip 100
    public void Skip_is_zero_based_offset(int page, int pageSize, int expected)
    {
        PageRequest request = new(page, pageSize);

        request.Skip.Should().Be(expected);
    }

    [Theory]
    [InlineData(10, 10)]
    [InlineData(200, 200)]                                  // Max allowed
    [InlineData(500, PageRequest.MaxPageSize)]              // Clamped down to max
    [InlineData(0, PageRequest.MinPageSize)]                // Clamped up from zero
    [InlineData(-5, PageRequest.MinPageSize)]               // Clamped up from negative
    public void Take_clamps_page_size_to_min_max(int requested, int expected)
    {
        PageRequest request = new(Page: 1, PageSize: requested);

        request.Take.Should().Be(expected);
    }

    [Fact]
    public void Skip_treats_zero_or_negative_page_as_first_page()
    {
        new PageRequest(0, 10).Skip.Should().Be(0);
        new PageRequest(-1, 10).Skip.Should().Be(0);
    }

    [Fact]
    public void Default_uses_min_page_and_default_page_size()
    {
        PageRequest.Default.Page.Should().Be(PageRequest.MinPage);
        PageRequest.Default.PageSize.Should().Be(PageRequest.DefaultPageSize);
    }
}
