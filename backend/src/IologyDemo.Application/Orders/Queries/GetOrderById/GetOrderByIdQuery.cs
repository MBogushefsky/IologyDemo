using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Orders.Dtos;
using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Orders.Errors;
using IologyDemo.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Orders.Queries.GetOrderById;

public sealed record GetOrderByIdQuery(Guid OrderId) : IRequest<Result<OrderDto>>;

public sealed class GetOrderByIdHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser) : IRequestHandler<GetOrderByIdQuery, Result<OrderDto>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<OrderDto>> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        OrderId orderId = new(request.OrderId);
        Order? order = await _db.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            .ConfigureAwait(false);

        if (order is null) return OrderErrors.NotFound;

        if (_currentUser.Role != UserRole.Admin && order.CustomerId != _currentUser.UserId)
        {
            return OrderErrors.NotFound;
        }

        return OrderDto.FromDomain(order);
    }
}
