using IologyDemo.Domain.Products;
using IologyDemo.Domain.Products.DomainEvents;

namespace IologyDemo.Domain.Tests.Products;

public sealed class ProductTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);
    private static readonly Sku DefaultSku = Sku.Create("WIDGET-1").Value;
    private static readonly Money DefaultPrice = Money.Create(9.99m, "USD").Value;

    private static Product MakeProduct(int stock = 10) =>
        Product.Create(DefaultSku, "Widget", "A nice widget", DefaultPrice, stock, ProductCategory.General, Now).Value;

    [Fact]
    public void Create_Valid_RaisesCreatedEvent()
    {
        Result<Product> result = Product.Create(
            DefaultSku, "Widget", "desc", DefaultPrice, 5, ProductCategory.Electronics, Now);

        result.IsSuccess.Should().BeTrue();
        result.Value.DomainEvents.OfType<ProductCreatedEvent>().Should().ContainSingle();
        result.Value.Category.Should().Be(ProductCategory.Electronics);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_NameEmpty_Fails(string? name)
    {
        Product.Create(DefaultSku, name, null, DefaultPrice, 1, ProductCategory.General, Now)
            .Error.Code.Should().Be("Product.NameEmpty");
    }

    [Fact]
    public void Create_NameTooLong_Fails()
    {
        string huge = new('a', Product.NameMaxLength + 1);

        Product.Create(DefaultSku, huge, null, DefaultPrice, 1, ProductCategory.General, Now)
            .Error.Code.Should().Be("Product.NameTooLong");
    }

    [Fact]
    public void Create_NegativeStock_Fails()
    {
        Product.Create(DefaultSku, "Widget", null, DefaultPrice, -1, ProductCategory.General, Now)
            .Error.Code.Should().Be("Product.NegativeStock");
    }

    [Fact]
    public void ChangePrice_DifferentCurrency_Fails()
    {
        Product p = MakeProduct();
        Money eur = Money.Create(5m, "EUR").Value;

        p.ChangePrice(eur, Now).Error.Code.Should().Be("Product.CurrencyMismatch");
    }

    [Fact]
    public void ChangePrice_SameValue_NoEvent()
    {
        Product p = MakeProduct();
        p.ClearDomainEvents();
        Money same = Money.Create(9.99m, "USD").Value;

        p.ChangePrice(same, Now.AddMinutes(1));

        p.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void ChangePrice_NewValue_RaisesEvent()
    {
        Product p = MakeProduct();
        p.ClearDomainEvents();
        Money next = Money.Create(12.50m, "USD").Value;

        p.ChangePrice(next, Now.AddMinutes(1));

        p.Price.Should().Be(next);
        p.DomainEvents.OfType<ProductPriceChangedEvent>().Should().ContainSingle();
    }

    [Fact]
    public void IncreaseStock_NegativeQuantity_Fails()
    {
        Product p = MakeProduct();

        p.IncreaseStock(-1, Now).Error.Code.Should().Be("Product.InvalidStockAdjustment");
    }

    [Fact]
    public void DecreaseStock_TooMuch_Fails()
    {
        Product p = MakeProduct(stock: 5);

        p.DecreaseStock(6, Now).Error.Code.Should().Be("Product.InsufficientStock");
    }

    [Fact]
    public void DecreaseStock_Valid_UpdatesStock()
    {
        Product p = MakeProduct(stock: 5);

        Result ok = p.DecreaseStock(3, Now);

        ok.IsSuccess.Should().BeTrue();
        p.StockOnHand.Should().Be(2);
    }

    [Fact]
    public void Rename_Empty_Fails()
    {
        Product p = MakeProduct();

        p.Rename("  ", Now).Error.Code.Should().Be("Product.NameEmpty");
    }
}
