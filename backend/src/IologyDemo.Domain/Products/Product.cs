using IologyDemo.Domain.Common;
using IologyDemo.Domain.Products.DomainEvents;
using IologyDemo.Domain.Products.Errors;

namespace IologyDemo.Domain.Products;

public sealed class Product : AggregateRoot<ProductId>
{
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 4000;

    private Product(
        ProductId id,
        Sku sku,
        string name,
        string description,
        Money price,
        int stockOnHand,
        ProductCategory category,
        DateTimeOffset createdAtUtc) : base(id)
    {
        Sku = sku;
        Name = name;
        Description = description;
        Price = price;
        StockOnHand = stockOnHand;
        Category = category;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public Sku Sku { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public Money Price { get; private set; }
    public int StockOnHand { get; private set; }
    public ProductCategory Category { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    // Optimistic concurrency token. EF populates it on load; SaveChanges includes it in the
    // WHERE clause of UPDATE/DELETE — concurrent edits surface as DbUpdateConcurrencyException
    // and the API translates that to 409 Conflict.
    public byte[]? RowVersion { get; private set; }

    public bool IsInStock => StockOnHand > 0;

    public static Result<Product> Create(
        Sku sku,
        string? name,
        string? description,
        Money price,
        int initialStock,
        ProductCategory category,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(sku);
        ArgumentNullException.ThrowIfNull(price);

        if (string.IsNullOrWhiteSpace(name))
        {
            return ProductValidation.NameEmpty;
        }
        if (name.Length > NameMaxLength)
        {
            return ProductValidation.NameTooLong(NameMaxLength);
        }

        string desc = (description ?? string.Empty).Trim();
        if (desc.Length > DescriptionMaxLength)
        {
            return ProductValidation.DescriptionTooLong(DescriptionMaxLength);
        }

        if (initialStock < 0)
        {
            return ProductValidation.NegativeStock;
        }

        var product = new Product(
            ProductId.New(),
            sku,
            name.Trim(),
            desc,
            price,
            initialStock,
            category,
            nowUtc);
        product.RaiseDomainEvent(new ProductCreatedEvent(product.Id, sku.Value, nowUtc));
        return product;
    }

    public Result Rename(string? newName, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            return Result.Failure(ProductValidation.NameEmpty);
        }
        string trimmed = newName.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            return Result.Failure(ProductValidation.NameTooLong(NameMaxLength));
        }
        if (Name == trimmed)
        {
            return Result.Success();
        }
        Name = trimmed;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result UpdateDescription(string? newDescription, DateTimeOffset nowUtc)
    {
        string desc = (newDescription ?? string.Empty).Trim();
        if (desc.Length > DescriptionMaxLength)
        {
            return Result.Failure(ProductValidation.DescriptionTooLong(DescriptionMaxLength));
        }
        if (Description == desc)
        {
            return Result.Success();
        }
        Description = desc;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result ChangePrice(Money newPrice, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(newPrice);
        if (Price.Currency != newPrice.Currency)
        {
            return Result.Failure(ProductValidation.CurrencyMismatch(Price.Currency, newPrice.Currency));
        }
        if (Price == newPrice)
        {
            return Result.Success();
        }
        decimal oldAmount = Price.Amount;
        Price = newPrice;
        UpdatedAtUtc = nowUtc;
        RaiseDomainEvent(new ProductPriceChangedEvent(Id, oldAmount, newPrice.Amount, newPrice.Currency, nowUtc));
        return Result.Success();
    }

    public Result IncreaseStock(int quantity, DateTimeOffset nowUtc)
    {
        if (quantity <= 0)
        {
            return Result.Failure(ProductErrors.InvalidStockAdjustment);
        }
        StockOnHand += quantity;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result DecreaseStock(int quantity, DateTimeOffset nowUtc)
    {
        if (quantity <= 0)
        {
            return Result.Failure(ProductErrors.InvalidStockAdjustment);
        }
        if (StockOnHand < quantity)
        {
            return Result.Failure(ProductErrors.InsufficientStock);
        }
        StockOnHand -= quantity;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    private Product() : base(default)
    {
        Sku = null!;
        Name = null!;
        Description = null!;
        Price = null!;
    }
}

internal static class ProductValidation
{
    public static readonly Error NameEmpty =
        Error.Validation("Product.NameEmpty", "Product name must not be empty.");
    public static readonly Error NegativeStock =
        Error.Validation("Product.NegativeStock", "Initial stock must be non-negative.");

    public static Error NameTooLong(int max) =>
        Error.Validation("Product.NameTooLong", $"Product name must be {max} characters or fewer.");
    public static Error DescriptionTooLong(int max) =>
        Error.Validation("Product.DescriptionTooLong", $"Product description must be {max} characters or fewer.");
    public static Error CurrencyMismatch(string current, string next) =>
        Error.Conflict("Product.CurrencyMismatch", $"Cannot change price currency from {current} to {next}.");
}
