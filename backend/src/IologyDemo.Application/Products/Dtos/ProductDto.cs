using IologyDemo.Domain.Products;

namespace IologyDemo.Application.Products.Dtos;

public sealed record ProductDto(
    Guid Id,
    string Sku,
    string Name,
    string Description,
    decimal PriceAmount,
    string PriceCurrency,
    int StockOnHand,
    ProductCategory Category,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc)
{
    public static ProductDto FromDomain(Product p)
    {
        ArgumentNullException.ThrowIfNull(p);
        return new ProductDto(
            p.Id.Value, p.Sku.Value, p.Name, p.Description,
            p.Price.Amount, p.Price.Currency,
            p.StockOnHand, p.Category,
            p.CreatedAtUtc, p.UpdatedAtUtc);
    }
}
