using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Orders.Dtos;
using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Orders.Errors;
using IologyDemo.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Orders.Commands.CancelOrder;

public sealed record CancelOrderCommand(Guid OrderId, string? Reason) : IRequest<Result<OrderDto>>;

public sealed class CancelOrderValidator : AbstractValidator<CancelOrderCommand>
{
    public CancelOrderValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(Order.CancellationReasonMaxLength);
    }
}

public sealed class CancelOrderHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IDateTime dateTime) : IRequestHandler<CancelOrderCommand, Result<OrderDto>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly IDateTime _dateTime = dateTime;

    public async Task<Result<OrderDto>> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        OrderId orderId = new(request.OrderId);
        Order? order = await _db.Orders
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            .ConfigureAwait(false);

        if (order is null) return OrderErrors.NotFound;

        // Customers may only cancel their own orders; admins can cancel any. Returning NotFound
        // (rather than Forbidden) avoids confirming the existence of someone else's order id.
        if (_currentUser.Role != UserRole.Admin && order.CustomerId != _currentUser.UserId)
        {
            return OrderErrors.NotFound;
        }

        Result transition = order.Cancel(request.Reason, _dateTime.UtcNow);
        if (transition.IsFailure) return transition.Error;

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return OrderDto.FromDomain(order);
    }
}
