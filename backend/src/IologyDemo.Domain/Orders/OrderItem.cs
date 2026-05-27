using IologyDemo.Domain.Products;

namespace IologyDemo.Domain.Orders;

public sealed class OrderItem
{
    private OrderItem(
        Guid id,
        ProductId productId,
        string productNameSnapshot,
        string skuSnapshot,
        Money unitPriceSnapshot,
        int quantity)
    {
        Id = id;
        ProductId = productId;
        ProductNameSnapshot = productNameSnapshot;
        SkuSnapshot = skuSnapshot;
        UnitPriceSnapshot = unitPriceSnapshot;
        Quantity = quantity;
    }

    public Guid Id { get; private set; }
    public ProductId ProductId { get; private set; }
    public string ProductNameSnapshot { get; private set; }
    public string SkuSnapshot { get; private set; }
    public Money UnitPriceSnapshot { get; private set; }
    public int Quantity { get; private set; }

    public Money LineTotal => UnitPriceSnapshot.MultiplyBy(Quantity).Value;

    internal static OrderItem Create(
        ProductId productId,
        string productNameSnapshot,
        string skuSnapshot,
        Money unitPriceSnapshot,
        int quantity) =>
        new(Guid.NewGuid(), productId, productNameSnapshot, skuSnapshot, unitPriceSnapshot, quantity);

    private OrderItem()
    {
        ProductNameSnapshot = null!;
        SkuSnapshot = null!;
        UnitPriceSnapshot = null!;
    }
}
