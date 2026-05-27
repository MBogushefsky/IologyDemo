using IologyDemo.Application.Common.Models;
using IologyDemo.Application.Products.Dtos;
using IologyDemo.Application.Products.Queries.ListProducts;
using IologyDemo.Application.Tests.TestHelpers;
using IologyDemo.Domain.Products;

namespace IologyDemo.Application.Tests.Products;

public sealed class ListProductsHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);

    private static async Task<(ListProductsHandler handler, StubDbContext db)> SeedAsync()
    {
        StubDbContext db = StubDbContext.NewInMemory();
        Product a = Product.Create(
            Sku.Create("ALPHA").Value, "Alpha widget", "Alpha description",
            Money.Create(5.00m, "USD").Value, 10, ProductCategory.General, Now).Value;
        Product b = Product.Create(
            Sku.Create("BRAVO").Value, "Bravo gadget", "Bravo description",
            Money.Create(25.00m, "USD").Value, 0, ProductCategory.Electronics, Now.AddMinutes(1)).Value;
        Product c = Product.Create(
            Sku.Create("CHARLIE").Value, "Charlie", "C description",
            Money.Create(15.00m, "USD").Value, 5, ProductCategory.General, Now.AddMinutes(2)).Value;
        db.Products.Add(a);
        db.Products.Add(b);
        db.Products.Add(c);
        await db.SaveChangesAsync(CancellationToken.None);
        return (new ListProductsHandler(db), db);
    }

    [Fact]
    public async Task Default_returns_all_paged_sorted_by_name_asc()
    {
        var (handler, _) = await SeedAsync();

        Result<PagedResult<ProductDto>> result = await handler.Handle(
            new ListProductsQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalCount.Should().Be(3);
        result.Value.Items.Select(p => p.Sku).Should().ContainInOrder("ALPHA", "BRAVO", "CHARLIE");
    }

    [Fact]
    public async Task Filter_by_category_returns_matching_only()
    {
        var (handler, _) = await SeedAsync();

        Result<PagedResult<ProductDto>> result = await handler.Handle(
            new ListProductsQuery(Category: ProductCategory.Electronics), CancellationToken.None);

        result.Value.Items.Should().ContainSingle()
            .Which.Sku.Should().Be("BRAVO");
    }

    [Fact]
    public async Task InStockOnly_filters_out_zero_stock()
    {
        var (handler, _) = await SeedAsync();

        Result<PagedResult<ProductDto>> result = await handler.Handle(
            new ListProductsQuery(InStockOnly: true), CancellationToken.None);

        result.Value.Items.Should().HaveCount(2);
        result.Value.Items.Should().NotContain(p => p.Sku == "BRAVO");
    }

    [Fact]
    public async Task Sort_by_price_desc()
    {
        var (handler, _) = await SeedAsync();

        Result<PagedResult<ProductDto>> result = await handler.Handle(
            new ListProductsQuery(Sort: ProductSort.PriceDesc), CancellationToken.None);

        result.Value.Items.Select(p => p.PriceAmount).Should().ContainInOrder(25.00m, 15.00m, 5.00m);
    }

    [Fact]
    public async Task Page_size_one_returns_first_item()
    {
        var (handler, _) = await SeedAsync();

        Result<PagedResult<ProductDto>> result = await handler.Handle(
            new ListProductsQuery(Page: 1, PageSize: 1), CancellationToken.None);

        result.Value.Items.Should().HaveCount(1);
        result.Value.TotalPages.Should().Be(3);
        result.Value.HasNext.Should().BeTrue();
        result.Value.HasPrevious.Should().BeFalse();
    }

    [Fact]
    public async Task Page_two_skips_first()
    {
        var (handler, _) = await SeedAsync();

        Result<PagedResult<ProductDto>> result = await handler.Handle(
            new ListProductsQuery(Page: 2, PageSize: 1), CancellationToken.None);

        result.Value.Items.Single().Sku.Should().Be("BRAVO");
        result.Value.HasPrevious.Should().BeTrue();
    }
}
