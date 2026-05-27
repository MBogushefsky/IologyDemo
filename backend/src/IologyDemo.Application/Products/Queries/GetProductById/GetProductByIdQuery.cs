using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Products.Dtos;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Products.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Products.Queries.GetProductById;

public sealed record GetProductByIdQuery(Guid ProductId) : IRequest<Result<ProductDto>>;

public sealed class GetProductByIdHandler(IApplicationDbContext db)
    : IRequestHandler<GetProductByIdQuery, Result<ProductDto>>
{
    private readonly IApplicationDbContext _db = db;

    public async Task<Result<ProductDto>> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        ProductId productId = new(request.ProductId);
        Product? product = await _db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken)
            .ConfigureAwait(false);

        if (product is null) return ProductErrors.NotFound;

        return ProductDto.FromDomain(product);
    }
}
