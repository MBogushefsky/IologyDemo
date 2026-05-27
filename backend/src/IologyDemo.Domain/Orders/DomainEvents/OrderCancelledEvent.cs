using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Orders.DomainEvents;

public sealed record OrderCancelledEvent(OrderId OrderId, string Reason, DateTimeOffset OccurredOnUtc) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
