using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Orders.DomainEvents;

public sealed record OrderShippedEvent(OrderId OrderId, DateTimeOffset OccurredOnUtc) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
