using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Common.Models;
using IologyDemo.Application.Products.Dtos;
using IologyDemo.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Products.Queries.ListProducts;

public sealed record ListProductsQuery(
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize,
    string? Search = null,
    ProductCategory? Category = null,
    bool? InStockOnly = null,
    ProductSort Sort = ProductSort.NameAsc) : IRequest<Result<PagedResult<ProductDto>>>;

public enum ProductSort
{
    NameAsc = 0,
    NameDesc = 1,
    PriceAsc = 2,
    PriceDesc = 3,
    NewestFirst = 4,
}

public sealed class ListProductsValidator : AbstractValidator<ListProductsQuery>
{
    public ListProductsValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(PageRequest.MinPage);
        RuleFor(x => x.PageSize).InclusiveBetween(PageRequest.MinPageSize, PageRequest.MaxPageSize);
        RuleFor(x => x.Search).MaximumLength(200);
    }
}

public sealed class ListProductsHandler(IApplicationDbContext db)
    : IRequestHandler<ListProductsQuery, Result<PagedResult<ProductDto>>>
{
    private readonly IApplicationDbContext _db = db;

    public async Task<Result<PagedResult<ProductDto>>> Handle(
        ListProductsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        PageRequest page = new(request.Page, request.PageSize);
        IQueryable<Product> query = _db.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            string s = request.Search.Trim();
            query = query.Where(p => EF.Functions.Like(p.Name, $"%{s}%"));
        }

        if (request.Category is { } category)
        {
            query = query.Where(p => p.Category == category);
        }

        if (request.InStockOnly == true)
        {
            query = query.Where(p => p.StockOnHand > 0);
        }

        query = request.Sort switch
        {
            ProductSort.NameDesc => query.OrderByDescending(p => p.Name),
            ProductSort.PriceAsc => query.OrderBy(p => p.Price.Amount),
            ProductSort.PriceDesc => query.OrderByDescending(p => p.Price.Amount),
            ProductSort.NewestFirst => query.OrderByDescending(p => p.CreatedAtUtc),
            _ => query.OrderBy(p => p.Name),
        };

        long total = await query.LongCountAsync(cancellationToken).ConfigureAwait(false);

        List<Product> items = await query
            .Skip(page.Skip)
            .Take(page.Take)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        IReadOnlyList<ProductDto> dtos = items.Select(ProductDto.FromDomain).ToList();
        return new PagedResult<ProductDto>(dtos, page.Page, page.Take, total);
    }
}
