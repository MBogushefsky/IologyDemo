using IologyDemo.Application.Common.Notifications;
using IologyDemo.Domain.Users.DomainEvents;
using MediatR;
using Microsoft.Extensions.Logging;

namespace IologyDemo.Application.Users.Notifications;

// Sample MediatR notification handler proving the domain-event dispatcher pipeline is wired.
// In a real system, integration handlers (welcome email, audit ledger, search indexer) would live here.
public sealed class UserRegisteredLogger(ILogger<UserRegisteredLogger> logger)
    : INotificationHandler<DomainEventNotification>
{
    private readonly ILogger<UserRegisteredLogger> _logger = logger;

    public Task Handle(DomainEventNotification notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        if (notification.Event is UserRegisteredEvent registered)
        {
            _logger.LogInformation(
                "User registered: {UserId} {Email} at {OccurredOnUtc}",
                registered.UserId, registered.Email, registered.OccurredOnUtc);
        }
        return Task.CompletedTask;
    }
}
