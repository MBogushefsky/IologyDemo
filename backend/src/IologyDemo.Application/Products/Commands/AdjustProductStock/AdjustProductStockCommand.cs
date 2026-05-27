using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Products.Dtos;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Products.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Products.Commands.AdjustProductStock;

public sealed record AdjustProductStockCommand(Guid ProductId, int Delta) : IRequest<Result<ProductDto>>;

public sealed class AdjustProductStockValidator : AbstractValidator<AdjustProductStockCommand>
{
    public AdjustProductStockValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Delta).NotEqual(0).WithMessage("Stock delta must be non-zero.");
    }
}

public sealed class AdjustProductStockHandler(
    IApplicationDbContext db,
    IDateTime dateTime) : IRequestHandler<AdjustProductStockCommand, Result<ProductDto>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly IDateTime _dateTime = dateTime;

    public async Task<Result<ProductDto>> Handle(AdjustProductStockCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        ProductId productId = new(request.ProductId);
        Product? product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken)
            .ConfigureAwait(false);

        if (product is null) return ProductErrors.NotFound;

        DateTimeOffset now = _dateTime.UtcNow;
        Result adjust = request.Delta > 0
            ? product.IncreaseStock(request.Delta, now)
            : product.DecreaseStock(-request.Delta, now);

        if (adjust.IsFailure) return adjust.Error;

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ProductDto.FromDomain(product);
    }
}
