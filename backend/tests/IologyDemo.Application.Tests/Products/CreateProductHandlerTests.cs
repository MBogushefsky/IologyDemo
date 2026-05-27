using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Products.Commands.CreateProduct;
using IologyDemo.Application.Products.Dtos;
using IologyDemo.Application.Tests.TestHelpers;
using IologyDemo.Domain.Products;

namespace IologyDemo.Application.Tests.Products;

public sealed class CreateProductHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);

    private static (CreateProductHandler handler, StubDbContext db) BuildSut()
    {
        StubDbContext db = StubDbContext.NewInMemory();
        IDateTime clock = Substitute.For<IDateTime>();
        clock.UtcNow.Returns(Now);
        return (new CreateProductHandler(db, clock), db);
    }

    [Fact]
    public async Task Happy_path_persists_product()
    {
        var (handler, db) = BuildSut();
        var command = new CreateProductCommand(
            Sku: "WIDGET-1",
            Name: "Widget",
            Description: "Nice widget",
            PriceAmount: 12.5m,
            PriceCurrency: "USD",
            InitialStock: 100,
            Category: ProductCategory.General);

        Result<ProductDto> result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Sku.Should().Be("WIDGET-1");
        db.Products.Should().ContainSingle();
    }

    [Fact]
    public async Task Duplicate_sku_returns_conflict()
    {
        var (handler, db) = BuildSut();
        Product existing = Product.Create(
            Sku.Create("WIDGET-1").Value, "Widget", "x",
            Money.Create(1m, "USD").Value, 1, ProductCategory.General, Now).Value;
        db.Products.Add(existing);
        await db.SaveChangesAsync(CancellationToken.None);

        Result<ProductDto> result = await handler.Handle(
            new CreateProductCommand("widget-1", "Other", null, 1m, "USD", 1, ProductCategory.General),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.SkuAlreadyInUse");
    }

    [Fact]
    public async Task Invalid_sku_returns_validation_error()
    {
        var (handler, _) = BuildSut();

        Result<ProductDto> result = await handler.Handle(
            new CreateProductCommand("", "Widget", null, 1m, "USD", 1, ProductCategory.General),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Sku.Empty");
    }
}
