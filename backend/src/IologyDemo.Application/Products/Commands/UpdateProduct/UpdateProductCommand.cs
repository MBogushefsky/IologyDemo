using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Products.Dtos;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Products.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Products.Commands.UpdateProduct;

public sealed record UpdateProductCommand(
    Guid ProductId,
    string Name,
    string? Description,
    ProductCategory Category) : IRequest<Result<ProductDto>>;

public sealed class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(Product.NameMaxLength);
        RuleFor(x => x.Description).MaximumLength(Product.DescriptionMaxLength);
    }
}

public sealed class UpdateProductHandler(
    IApplicationDbContext db,
    IDateTime dateTime) : IRequestHandler<UpdateProductCommand, Result<ProductDto>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly IDateTime _dateTime = dateTime;

    public async Task<Result<ProductDto>> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        ProductId productId = new(request.ProductId);
        Product? product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken)
            .ConfigureAwait(false);

        if (product is null)
        {
            return ProductErrors.NotFound;
        }

        DateTimeOffset now = _dateTime.UtcNow;
        Result rename = product.Rename(request.Name, now);
        if (rename.IsFailure) return rename.Error;

        Result desc = product.UpdateDescription(request.Description, now);
        if (desc.IsFailure) return desc.Error;

        if (product.Category != request.Category)
        {
            // Category is a simple enum reassignment; surface as a small Product method later if business rules grow.
            typeof(Product).GetProperty(nameof(Product.Category))!
                .SetValue(product, request.Category);
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ProductDto.FromDomain(product);
    }
}
