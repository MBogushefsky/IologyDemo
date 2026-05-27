using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Orders.Dtos;
using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Orders.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Orders.Commands.ConfirmOrder;

public sealed record ConfirmOrderCommand(Guid OrderId) : IRequest<Result<OrderDto>>;

public sealed class ConfirmOrderValidator : AbstractValidator<ConfirmOrderCommand>
{
    public ConfirmOrderValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
    }
}

public sealed class ConfirmOrderHandler(
    IApplicationDbContext db,
    IDateTime dateTime) : IRequestHandler<ConfirmOrderCommand, Result<OrderDto>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly IDateTime _dateTime = dateTime;

    public async Task<Result<OrderDto>> Handle(ConfirmOrderCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        OrderId orderId = new(request.OrderId);
        Order? order = await _db.Orders
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            .ConfigureAwait(false);

        if (order is null) return OrderErrors.NotFound;

        Result transition = order.Confirm(_dateTime.UtcNow);
        if (transition.IsFailure) return transition.Error;

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return OrderDto.FromDomain(order);
    }
}
