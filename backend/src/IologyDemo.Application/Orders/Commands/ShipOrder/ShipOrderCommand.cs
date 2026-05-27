using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Orders.Dtos;
using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Orders.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Orders.Commands.ShipOrder;

public sealed record ShipOrderCommand(Guid OrderId) : IRequest<Result<OrderDto>>;

public sealed class ShipOrderValidator : AbstractValidator<ShipOrderCommand>
{
    public ShipOrderValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
    }
}

public sealed class ShipOrderHandler(
    IApplicationDbContext db,
    IDateTime dateTime) : IRequestHandler<ShipOrderCommand, Result<OrderDto>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly IDateTime _dateTime = dateTime;

    public async Task<Result<OrderDto>> Handle(ShipOrderCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        OrderId orderId = new(request.OrderId);
        Order? order = await _db.Orders
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            .ConfigureAwait(false);

        if (order is null) return OrderErrors.NotFound;

        Result transition = order.Ship(_dateTime.UtcNow);
        if (transition.IsFailure) return transition.Error;

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return OrderDto.FromDomain(order);
    }
}
