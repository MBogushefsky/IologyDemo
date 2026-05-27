using System.Text.Json;
using FluentAssertions;
using IologyDemo.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace IologyDemo.Api.IntegrationTests.Unit.Middleware;

public sealed class RequestBodySizeLimitMiddlewareTests
{
    private static (RequestBodySizeLimitMiddleware mw, DefaultHttpContext ctx) Build(
        long? contentLength,
        long maxBytes = 1024,
        Func<HttpContext, Task>? next = null)
    {
        next ??= _ => Task.CompletedTask;
        DefaultHttpContext context = new()
        {
            Response = { Body = new MemoryStream() },
        };
        if (contentLength is not null)
        {
            context.Request.ContentLength = contentLength;
        }
        RequestBodySizeLimitMiddleware mw = new(c => next(c), maxBytes);
        return (mw, context);
    }

    [Fact]
    public async Task Returns_413_when_content_length_exceeds_limit()
    {
        var (mw, ctx) = Build(contentLength: 2048, maxBytes: 1024);

        await mw.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(StatusCodes.Status413PayloadTooLarge);
        ctx.Response.ContentType.Should().Be("application/problem+json");
        ctx.Response.Body.Seek(0, SeekOrigin.Begin);
        JsonDocument doc = JsonDocument.Parse(ctx.Response.Body);
        doc.RootElement.GetProperty("status").GetInt32().Should().Be(413);
        doc.RootElement.GetProperty("title").GetString().Should().Be("Payload Too Large");
        doc.RootElement.GetProperty("detail").GetString().Should().Contain("1024");
    }

    [Fact]
    public async Task Passes_through_when_content_length_at_or_below_limit()
    {
        bool nextCalled = false;
        var (mw, ctx) = Build(
            contentLength: 1024,
            maxBytes: 1024,
            next: _ => { nextCalled = true; return Task.CompletedTask; });

        await mw.InvokeAsync(ctx);

        nextCalled.Should().BeTrue();
        ctx.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Passes_through_when_content_length_is_absent()
    {
        bool nextCalled = false;
        var (mw, ctx) = Build(
            contentLength: null,
            maxBytes: 1024,
            next: _ => { nextCalled = true; return Task.CompletedTask; });

        await mw.InvokeAsync(ctx);

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public void Throws_when_constructed_with_non_positive_limit()
    {
        Action act = () => _ = new RequestBodySizeLimitMiddleware(_ => Task.CompletedTask, maxBytes: 0);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task Throws_when_invoked_with_null_context()
    {
        RequestBodySizeLimitMiddleware mw = new(_ => Task.CompletedTask, maxBytes: 1024);

        Func<Task> act = () => mw.InvokeAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }
}
