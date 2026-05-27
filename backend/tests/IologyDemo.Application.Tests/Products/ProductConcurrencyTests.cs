using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Products.Commands.ChangeProductPrice;
using IologyDemo.Application.Products.Dtos;
using IologyDemo.Application.Tests.TestHelpers;
using IologyDemo.Domain.Products;

namespace IologyDemo.Application.Tests.Products;

public sealed class ProductConcurrencyTests
{
    // The Product.RowVersion column is an EF concurrency token. EF includes it in the WHERE clause
    // of UPDATE and throws DbUpdateConcurrencyException if the row was modified in between.
    // Note: the in-memory EF provider does not exercise concurrency tokens — full conflict
    // simulation lives in the integration suite against real SQL Server. These tests assert the
    // property exists and is wired so EF can populate it on materialisation.

    [Fact]
    public void Product_exposes_RowVersion_property_for_EF_concurrency_token()
    {
        Product p = Product.Create(
            Sku.Create("WIDGET").Value, "Widget", "x",
            Money.Create(10m, "USD").Value, 1, ProductCategory.General,
            new DateTimeOffset(2026, 5, 25, 12, 0, 0, TimeSpan.Zero)).Value;

        p.RowVersion.Should().BeNull();

        System.Reflection.PropertyInfo? info = typeof(Product).GetProperty(nameof(Product.RowVersion));
        info.Should().NotBeNull();
        info!.CanRead.Should().BeTrue();
        info.GetSetMethod(nonPublic: true).Should().NotBeNull();
    }

    [Fact]
    public async Task ChangeProductPrice_succeeds_when_no_concurrent_modification()
    {
        StubDbContext db = StubDbContext.NewInMemory();
        DateTimeOffset now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);
        Product p = Product.Create(
            Sku.Create("WIDGET").Value, "Widget", "x",
            Money.Create(10m, "USD").Value, 1, ProductCategory.General, now).Value;
        db.Products.Add(p);
        await db.SaveChangesAsync(CancellationToken.None);

        IDateTime clock = Substitute.For<IDateTime>();
        clock.UtcNow.Returns(now);
        ChangeProductPriceHandler handler = new(db, clock);

        Result<ProductDto> result = await handler.Handle(
            new ChangeProductPriceCommand(p.Id.Value, 15m, "USD"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }
}
