using IologyDemo.Application.Common.Notifications;
using IologyDemo.Domain.Common;
using IologyDemo.Infrastructure.Services;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace IologyDemo.Infrastructure.Tests.Services;

public sealed class MediatRDomainEventDispatcherTests
{
    private sealed record FakeDomainEvent(Guid EventId, DateTimeOffset OccurredOnUtc, string Tag) : IDomainEvent;

    private static MediatRDomainEventDispatcher Build(IPublisher publisher) =>
        new(publisher, NullLogger<MediatRDomainEventDispatcher>.Instance);

    [Fact]
    public async Task Empty_event_list_does_not_publish_anything()
    {
        IPublisher publisher = Substitute.For<IPublisher>();
        MediatRDomainEventDispatcher dispatcher = Build(publisher);

        await dispatcher.DispatchAsync([], CancellationToken.None);

        await publisher.DidNotReceiveWithAnyArgs().Publish(default!, default);
    }

    [Fact]
    public async Task Null_event_list_throws_argument_null()
    {
        MediatRDomainEventDispatcher dispatcher = Build(Substitute.For<IPublisher>());

        Func<Task> act = () => dispatcher.DispatchAsync(null!, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task Each_event_is_wrapped_in_DomainEventNotification_and_published_in_order()
    {
        IPublisher publisher = Substitute.For<IPublisher>();
        List<IDomainEvent> seen = [];
        publisher
            .Publish(Arg.Any<DomainEventNotification>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                DomainEventNotification note = callInfo.Arg<DomainEventNotification>();
                seen.Add(note.Event);
                return Task.CompletedTask;
            });

        MediatRDomainEventDispatcher dispatcher = Build(publisher);

        FakeDomainEvent first = new(Guid.NewGuid(), DateTimeOffset.UtcNow, "first");
        FakeDomainEvent second = new(Guid.NewGuid(), DateTimeOffset.UtcNow, "second");
        FakeDomainEvent third = new(Guid.NewGuid(), DateTimeOffset.UtcNow, "third");

        await dispatcher.DispatchAsync([first, second, third], CancellationToken.None);

        seen.Should().HaveCount(3);
        seen.Should().ContainInOrder(first, second, third);
        await publisher.Received(3)
            .Publish(Arg.Any<DomainEventNotification>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CancellationToken_is_threaded_to_the_publisher()
    {
        IPublisher publisher = Substitute.For<IPublisher>();
        MediatRDomainEventDispatcher dispatcher = Build(publisher);

        using CancellationTokenSource cts = new();
        FakeDomainEvent ev = new(Guid.NewGuid(), DateTimeOffset.UtcNow, "x");

        await dispatcher.DispatchAsync([ev], cts.Token);

        await publisher.Received(1)
            .Publish(Arg.Any<DomainEventNotification>(), cts.Token);
    }
}
