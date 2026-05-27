using IologyDemo.Domain.Common;
using MediatR;

namespace IologyDemo.Application.Common.Notifications;

// Adapter so MediatR's INotification pipeline can publish raw IDomainEvent values
// without forcing the Domain assembly to take a MediatR dependency.
public sealed record DomainEventNotification(IDomainEvent Event) : INotification;
