using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Common.Notifications;
using IologyDemo.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace IologyDemo.Infrastructure.Services;

public sealed class MediatRDomainEventDispatcher(
    IPublisher publisher,
    ILogger<MediatRDomainEventDispatcher> logger) : IDomainEventDispatcher
{
    private readonly IPublisher _publisher = publisher;
    private readonly ILogger<MediatRDomainEventDispatcher> _logger = logger;

    public async Task DispatchAsync(IReadOnlyCollection<IDomainEvent> events, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(events);
        if (events.Count == 0)
        {
            return;
        }

        foreach (IDomainEvent domainEvent in events)
        {
            DomainEventNotification notification = new(domainEvent);
            _logger.LogInformation(
                "Publishing domain event {EventName} ({EventId})",
                domainEvent.GetType().Name,
                domainEvent.EventId);
            await _publisher.Publish(notification, cancellationToken).ConfigureAwait(false);
        }
    }
}
