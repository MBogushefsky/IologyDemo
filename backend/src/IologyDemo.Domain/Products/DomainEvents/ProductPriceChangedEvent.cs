using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Products.DomainEvents;

public sealed record ProductPriceChangedEvent(
    ProductId ProductId,
    decimal OldAmount,
    decimal NewAmount,
    string Currency,
    DateTimeOffset OccurredOnUtc) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
