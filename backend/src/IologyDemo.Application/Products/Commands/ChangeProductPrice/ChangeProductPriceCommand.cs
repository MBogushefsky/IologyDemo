using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Products.Dtos;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Products.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Products.Commands.ChangeProductPrice;

public sealed record ChangeProductPriceCommand(Guid ProductId, decimal Amount, string Currency)
    : IRequest<Result<ProductDto>>;

public sealed class ChangeProductPriceValidator : AbstractValidator<ChangeProductPriceCommand>
{
    public ChangeProductPriceValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Currency).NotEmpty().Length(3);
    }
}

public sealed class ChangeProductPriceHandler(
    IApplicationDbContext db,
    IDateTime dateTime) : IRequestHandler<ChangeProductPriceCommand, Result<ProductDto>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly IDateTime _dateTime = dateTime;

    public async Task<Result<ProductDto>> Handle(ChangeProductPriceCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        ProductId productId = new(request.ProductId);
        Product? product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken)
            .ConfigureAwait(false);
        if (product is null) return ProductErrors.NotFound;

        Result<Money> moneyResult = Money.Create(request.Amount, request.Currency);
        if (moneyResult.IsFailure) return moneyResult.Error;

        Result change = product.ChangePrice(moneyResult.Value, _dateTime.UtcNow);
        if (change.IsFailure) return change.Error;

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ProductDto.FromDomain(product);
    }
}
