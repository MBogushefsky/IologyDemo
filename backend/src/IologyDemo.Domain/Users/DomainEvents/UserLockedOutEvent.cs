using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Users.DomainEvents;

public sealed record UserLockedOutEvent(UserId UserId, DateTimeOffset LockoutEndUtc, DateTimeOffset OccurredOnUtc) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
