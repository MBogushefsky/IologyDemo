using IologyDemo.Domain.Common;

namespace IologyDemo.Application.Common.Abstractions;

public interface IDomainEventDispatcher
{
    public Task DispatchAsync(IReadOnlyCollection<IDomainEvent> events, CancellationToken cancellationToken);
}
