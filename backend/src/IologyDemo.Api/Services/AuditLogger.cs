using Microsoft.Extensions.Logging;

namespace IologyDemo.Api.Controllers;

// System-wide structured audit-log primitive. Downstream sinks (file, Elastic, Splunk) filter on
// `SecurityEvent=true` to build an immutable audit ledger separate from operational logs. Lives
// next to AuthController but is reachable by any controller or middleware that needs to emit
// security-relevant events with a consistent shape.
internal static class AuditLogger
{
    public const string AnonymousSubject = "anonymous";
    public const string UnknownErrorCode = "unknown";

    public static void LogAuthEvent(
        ILogger logger,
        string action,
        string? subject,
        bool success,
        string? errorCode)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);

        if (success)
        {
            logger.LogInformation(
                "Auth event {Action} for {Subject} succeeded. SecurityEvent={SecurityEvent}",
                action, subject ?? AnonymousSubject, true);
        }
        else
        {
            logger.LogWarning(
                "Auth event {Action} for {Subject} failed with {ErrorCode}. SecurityEvent={SecurityEvent}",
                action, subject ?? AnonymousSubject, errorCode ?? UnknownErrorCode, true);
        }
    }
}
