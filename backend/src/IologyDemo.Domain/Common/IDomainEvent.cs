namespace IologyDemo.Domain.Common;

public interface IDomainEvent
{
    public Guid EventId { get; }
    public DateTimeOffset OccurredOnUtc { get; }
}
