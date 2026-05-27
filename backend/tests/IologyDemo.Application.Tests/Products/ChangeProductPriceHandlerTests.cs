using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Products.Commands.ChangeProductPrice;
using IologyDemo.Application.Products.Dtos;
using IologyDemo.Application.Tests.TestHelpers;
using IologyDemo.Domain.Products;

namespace IologyDemo.Application.Tests.Products;

public sealed class ChangeProductPriceHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);

    private static async Task<(ChangeProductPriceHandler handler, StubDbContext db, Guid productId)>
        SeedAsync(decimal initialPrice = 10m, string currency = "USD")
    {
        StubDbContext db = StubDbContext.NewInMemory();
        Product p = Product.Create(
            Sku.Create("WIDGET").Value, "Widget", "x",
            Money.Create(initialPrice, currency).Value, 10, ProductCategory.General, Now).Value;
        db.Products.Add(p);
        await db.SaveChangesAsync(CancellationToken.None);
        IDateTime clock = Substitute.For<IDateTime>();
        clock.UtcNow.Returns(Now);
        return (new ChangeProductPriceHandler(db, clock), db, p.Id.Value);
    }

    [Fact]
    public async Task Happy_path_updates_price()
    {
        var (handler, _, id) = await SeedAsync();

        Result<ProductDto> result = await handler.Handle(
            new ChangeProductPriceCommand(id, 12.50m, "USD"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.PriceAmount.Should().Be(12.50m);
    }

    [Fact]
    public async Task Unknown_product_returns_NotFound()
    {
        var (handler, _, _) = await SeedAsync();

        Result<ProductDto> result = await handler.Handle(
            new ChangeProductPriceCommand(Guid.NewGuid(), 1m, "USD"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.NotFound");
    }

    [Fact]
    public async Task Invalid_currency_returns_unsupported_currency()
    {
        var (handler, _, id) = await SeedAsync();

        Result<ProductDto> result = await handler.Handle(
            new ChangeProductPriceCommand(id, 1m, "ZZZ"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Money.UnsupportedCurrency");
    }

    [Fact]
    public async Task Different_currency_returns_CurrencyMismatch()
    {
        var (handler, _, id) = await SeedAsync(currency: "USD");

        Result<ProductDto> result = await handler.Handle(
            new ChangeProductPriceCommand(id, 1m, "EUR"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.CurrencyMismatch");
    }
}
