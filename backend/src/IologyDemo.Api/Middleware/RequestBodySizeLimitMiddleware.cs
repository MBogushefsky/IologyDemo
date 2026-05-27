using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace IologyDemo.Api.Middleware;

// Defence in depth: Kestrel already enforces `MaxRequestBodySize` at the server boundary, but a
// Content-Length pre-check at the application layer means the same DoS guard applies behind any
// reverse proxy, alternate server, or in-process test host (TestServer/WebApplicationFactory).
public sealed class RequestBodySizeLimitMiddleware
{
    public const long DefaultMaxBytes = 64L * 1024L;

    private readonly RequestDelegate _next;
    private readonly long _maxBytes;

    public RequestBodySizeLimitMiddleware(RequestDelegate next, long maxBytes = DefaultMaxBytes)
    {
        if (maxBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxBytes), "Must be positive.");
        }
        _next = next;
        _maxBytes = maxBytes;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Request.ContentLength is { } declared && declared > _maxBytes)
        {
            await WriteTooLargeAsync(context).ConfigureAwait(false);
            return;
        }

        await _next(context).ConfigureAwait(false);
    }

    private async Task WriteTooLargeAsync(HttpContext context)
    {
        ProblemDetails problem = new()
        {
            Type = "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.11",
            Title = "Payload Too Large",
            Status = StatusCodes.Status413PayloadTooLarge,
            Detail =
                $"Request body exceeds the maximum allowed size of {_maxBytes.ToString(CultureInfo.InvariantCulture)} bytes.",
        };
        context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
        context.Response.ContentType = "application/problem+json";
        context.Response.Headers[HeaderNames.CacheControl] = "no-store";
        string payload = JsonSerializer.Serialize(problem);
        await context.Response.WriteAsync(payload).ConfigureAwait(false);
    }
}
