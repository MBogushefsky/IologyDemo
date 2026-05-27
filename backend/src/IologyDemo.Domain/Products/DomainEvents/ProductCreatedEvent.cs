using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Products.DomainEvents;

public sealed record ProductCreatedEvent(ProductId ProductId, string Sku, DateTimeOffset OccurredOnUtc) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
