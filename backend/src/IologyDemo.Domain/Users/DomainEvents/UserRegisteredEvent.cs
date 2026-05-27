using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Users.DomainEvents;

public sealed record UserRegisteredEvent(UserId UserId, string Email, DateTimeOffset OccurredOnUtc) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
