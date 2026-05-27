using FluentAssertions;
using IologyDemo.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace IologyDemo.Api.IntegrationTests.Unit.Middleware;

public sealed class CorrelationIdMiddlewareTests
{
    [Fact]
    public async Task Generates_new_correlation_id_when_header_missing()
    {
        DefaultHttpContext context = new();
        CorrelationIdMiddleware mw = new(_ => Task.CompletedTask);

        await mw.InvokeAsync(context);

        context.Response.Headers.TryGetValue(CorrelationIdMiddleware.HeaderName, out var value).Should().BeTrue();
        value.ToString().Should().HaveLength(32);
        context.TraceIdentifier.Should().Be(value.ToString());
    }

    [Fact]
    public async Task Reuses_provided_correlation_id()
    {
        DefaultHttpContext context = new();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = "supplied-correlation-id";
        CorrelationIdMiddleware mw = new(_ => Task.CompletedTask);

        await mw.InvokeAsync(context);

        context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString().Should().Be("supplied-correlation-id");
        context.TraceIdentifier.Should().Be("supplied-correlation-id");
    }

    [Fact]
    public async Task Whitespace_header_falls_back_to_generated_id()
    {
        DefaultHttpContext context = new();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = "   ";
        CorrelationIdMiddleware mw = new(_ => Task.CompletedTask);

        await mw.InvokeAsync(context);

        context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString().Should().HaveLength(32);
    }

    [Fact]
    public async Task Calls_next_in_pipeline()
    {
        bool called = false;
        DefaultHttpContext context = new();
        CorrelationIdMiddleware mw = new(_ => { called = true; return Task.CompletedTask; });

        await mw.InvokeAsync(context);

        called.Should().BeTrue();
    }
}
