using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Users.DomainEvents;

public sealed record UserPasswordChangedEvent(UserId UserId, DateTimeOffset OccurredOnUtc) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
