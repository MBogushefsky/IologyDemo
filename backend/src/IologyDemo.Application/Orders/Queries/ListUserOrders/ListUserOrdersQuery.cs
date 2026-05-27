using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Common.Models;
using IologyDemo.Application.Orders.Dtos;
using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Users.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Orders.Queries.ListUserOrders;

public sealed record ListUserOrdersQuery(
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize,
    OrderStatus? Status = null) : IRequest<Result<PagedResult<OrderDto>>>;

public sealed class ListUserOrdersValidator : AbstractValidator<ListUserOrdersQuery>
{
    public ListUserOrdersValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(PageRequest.MinPage);
        RuleFor(x => x.PageSize).InclusiveBetween(PageRequest.MinPageSize, PageRequest.MaxPageSize);
    }
}

public sealed class ListUserOrdersHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser) : IRequestHandler<ListUserOrdersQuery, Result<PagedResult<OrderDto>>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<PagedResult<OrderDto>>> Handle(
        ListUserOrdersQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (_currentUser.UserId is not { } customerId)
        {
            return UserErrors.NotFound;
        }

        PageRequest page = new(request.Page, request.PageSize);
        IQueryable<Order> query = _db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == customerId);

        if (request.Status is { } status)
        {
            query = query.Where(o => o.Status == status);
        }

        query = query.OrderByDescending(o => o.CreatedAtUtc);

        long total = await query.LongCountAsync(cancellationToken).ConfigureAwait(false);
        List<Order> items = await query
            .Skip(page.Skip)
            .Take(page.Take)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        IReadOnlyList<OrderDto> dtos = items.Select(OrderDto.FromDomain).ToList();
        return new PagedResult<OrderDto>(dtos, page.Page, page.Take, total);
    }
}
