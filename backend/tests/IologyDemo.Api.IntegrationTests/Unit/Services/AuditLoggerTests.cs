using FluentAssertions;
using IologyDemo.Api.Controllers;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Xunit;

namespace IologyDemo.Api.IntegrationTests.Unit.Services;

public sealed class AuditLoggerTests
{
    private static ILogger BuildLogger()
    {
        ILogger logger = Substitute.For<ILogger>();
        logger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);
        return logger;
    }

    [Fact]
    public void Successful_auth_event_is_logged_at_Information_with_SecurityEvent_flag()
    {
        ILogger logger = BuildLogger();

        AuditLogger.LogAuthEvent(logger, action: "login", subject: "user@example.com",
            success: true, errorCode: null);

        logger.Received(1).Log(
            LogLevel.Information,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains("login", StringComparison.Ordinal)
                && o.ToString()!.Contains("user@example.com", StringComparison.Ordinal)
                && o.ToString()!.Contains("SecurityEvent", StringComparison.Ordinal)
                && o.ToString()!.Contains("True", StringComparison.Ordinal)),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public void Failed_auth_event_is_logged_at_Warning_with_error_code()
    {
        ILogger logger = BuildLogger();

        AuditLogger.LogAuthEvent(logger, action: "login", subject: "user@example.com",
            success: false, errorCode: "User.InvalidCredentials");

        logger.Received(1).Log(
            LogLevel.Warning,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains("User.InvalidCredentials", StringComparison.Ordinal)
                && o.ToString()!.Contains("SecurityEvent", StringComparison.Ordinal)
                && o.ToString()!.Contains("True", StringComparison.Ordinal)),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public void Null_subject_is_normalised_to_anonymous_constant()
    {
        ILogger logger = BuildLogger();

        AuditLogger.LogAuthEvent(logger, action: "refresh", subject: null,
            success: true, errorCode: null);

        logger.Received(1).Log(
            LogLevel.Information,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains(AuditLogger.AnonymousSubject, StringComparison.Ordinal)),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public void Null_error_code_on_failure_is_normalised_to_unknown_constant()
    {
        ILogger logger = BuildLogger();

        AuditLogger.LogAuthEvent(logger, action: "refresh", subject: "u",
            success: false, errorCode: null);

        logger.Received(1).Log(
            LogLevel.Warning,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains(AuditLogger.UnknownErrorCode, StringComparison.Ordinal)),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public void Null_logger_throws_argument_null()
    {
        Action act = () => AuditLogger.LogAuthEvent(null!, "a", "s", true, null);

        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_or_whitespace_action_throws(string? action)
    {
        ILogger logger = BuildLogger();

        Action act = () => AuditLogger.LogAuthEvent(logger, action!, "s", true, null);

        act.Should().Throw<ArgumentException>();
    }
}
