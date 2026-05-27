using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Products.Errors;

public static class ProductErrors
{
    public static readonly Error NotFound =
        Error.NotFound("Product.NotFound", "Product was not found.");

    public static readonly Error SkuAlreadyInUse =
        Error.Conflict("Product.SkuAlreadyInUse", "A product with that SKU already exists.");

    public static readonly Error OutOfStock =
        Error.Conflict("Product.OutOfStock", "Product is out of stock.");

    public static readonly Error InsufficientStock =
        Error.Conflict("Product.InsufficientStock", "Not enough stock to fulfill the requested quantity.");

    public static readonly Error InvalidStockAdjustment =
        Error.Validation("Product.InvalidStockAdjustment", "Stock adjustment quantity must be greater than zero.");
}
