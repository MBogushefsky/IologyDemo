using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Products.Dtos;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Products.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Products.Commands.CreateProduct;

public sealed record CreateProductCommand(
    string Sku,
    string Name,
    string? Description,
    decimal PriceAmount,
    string PriceCurrency,
    int InitialStock,
    ProductCategory Category) : IRequest<Result<ProductDto>>;

public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(Sku.MaxLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(Product.NameMaxLength);
        RuleFor(x => x.Description).MaximumLength(Product.DescriptionMaxLength);
        RuleFor(x => x.PriceCurrency).NotEmpty().Length(3);
        RuleFor(x => x.PriceAmount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.InitialStock).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateProductHandler(
    IApplicationDbContext db,
    IDateTime dateTime) : IRequestHandler<CreateProductCommand, Result<ProductDto>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly IDateTime _dateTime = dateTime;

    public async Task<Result<ProductDto>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<Sku> skuResult = Sku.Create(request.Sku);
        if (skuResult.IsFailure) return skuResult.Error;

        Result<Money> priceResult = Money.Create(request.PriceAmount, request.PriceCurrency);
        if (priceResult.IsFailure) return priceResult.Error;

        bool skuTaken = await _db.Products
            .AsNoTracking()
            .AnyAsync(p => p.Sku == skuResult.Value, cancellationToken)
            .ConfigureAwait(false);
        if (skuTaken)
        {
            return ProductErrors.SkuAlreadyInUse;
        }

        Result<Product> productResult = Product.Create(
            skuResult.Value, request.Name, request.Description, priceResult.Value,
            request.InitialStock, request.Category, _dateTime.UtcNow);

        if (productResult.IsFailure) return productResult.Error;

        _db.Products.Add(productResult.Value);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ProductDto.FromDomain(productResult.Value);
    }
}
