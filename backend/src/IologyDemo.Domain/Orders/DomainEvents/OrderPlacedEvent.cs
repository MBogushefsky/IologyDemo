using IologyDemo.Domain.Common;
using IologyDemo.Domain.Users;

namespace IologyDemo.Domain.Orders.DomainEvents;

public sealed record OrderPlacedEvent(
    OrderId OrderId,
    UserId CustomerId,
    decimal TotalAmount,
    string Currency,
    DateTimeOffset OccurredOnUtc) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
