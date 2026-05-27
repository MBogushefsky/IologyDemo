using IologyDemo.Application.Common.Behaviors;
using MediatR;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace IologyDemo.Application.Tests.Common.Behaviors;

public sealed class LoggingBehaviorTests
{
    public sealed record SampleQuery(int Value) : IRequest<int>;

    private static (LoggingBehavior<SampleQuery, int> behavior, ILogger<LoggingBehavior<SampleQuery, int>> logger)
        Build()
    {
        ILogger<LoggingBehavior<SampleQuery, int>> logger = Substitute.For<ILogger<LoggingBehavior<SampleQuery, int>>>();
        logger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);
        return (new LoggingBehavior<SampleQuery, int>(logger), logger);
    }

    [Fact]
    public async Task Logs_handling_then_handled_on_success()
    {
        var (behavior, logger) = Build();

        int result = await behavior.Handle(
            new SampleQuery(42),
            () => Task.FromResult(42),
            CancellationToken.None);

        result.Should().Be(42);
        logger.Received().Log(
            LogLevel.Information,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains("Handling SampleQuery", StringComparison.Ordinal)),
            null,
            Arg.Any<Func<object, Exception?, string>>());
        logger.Received().Log(
            LogLevel.Information,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains("Handled SampleQuery", StringComparison.Ordinal)
                && o.ToString()!.Contains("ms", StringComparison.Ordinal)),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public async Task Logs_failure_and_rethrows_when_handler_throws()
    {
        var (behavior, logger) = Build();
        InvalidOperationException boom = new("handler exploded");

        Func<Task> act = () => behavior.Handle(
            new SampleQuery(1),
            () => Task.FromException<int>(boom),
            CancellationToken.None);

        InvalidOperationException thrown = (await act.Should().ThrowAsync<InvalidOperationException>())
            .Which;
        thrown.Should().BeSameAs(boom);
        logger.Received().Log(
            LogLevel.Error,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains("Failure handling SampleQuery", StringComparison.Ordinal)),
            boom,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public async Task Null_next_throws_argument_null()
    {
        var (behavior, _) = Build();

        Func<Task> act = () => behavior.Handle(new SampleQuery(1), null!, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }
}
