using System.Text.Json;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using IologyDemo.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace IologyDemo.Api.IntegrationTests.Unit.Middleware;

public sealed class ExceptionHandlingMiddlewareTests
{
    private static (ExceptionHandlingMiddleware mw, DefaultHttpContext ctx) Build(
        RequestDelegate next,
        bool isDev = false)
    {
        DefaultHttpContext context = new()
        {
            Response = { Body = new MemoryStream() },
        };
        IHostEnvironment env = Substitute.For<IHostEnvironment>();
        env.EnvironmentName.Returns(isDev ? Environments.Development : Environments.Production);
        ExceptionHandlingMiddleware mw = new(
            next,
            NullLogger<ExceptionHandlingMiddleware>.Instance,
            env);
        return (mw, context);
    }

    [Fact]
    public async Task ValidationException_yields_400_with_field_map()
    {
        ValidationException ex = new(new[]
        {
            new ValidationFailure("Email", "Email is required"),
            new ValidationFailure("Password", "Too short"),
            new ValidationFailure("Password", "No digits"),
        });
        var (mw, ctx) = Build(_ => throw ex);

        await mw.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        ctx.Response.ContentType.Should().Be("application/problem+json");
        ctx.Response.Body.Seek(0, SeekOrigin.Begin);
        JsonDocument doc = JsonDocument.Parse(ctx.Response.Body);
        doc.RootElement.GetProperty("status").GetInt32().Should().Be(400);
        doc.RootElement.GetProperty("errors").GetProperty("Password").GetArrayLength().Should().Be(2);
    }

    [Fact]
    public async Task Generic_exception_in_production_hides_details()
    {
        var (mw, ctx) = Build(_ => throw new InvalidOperationException("internal-detail"));

        await mw.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        ctx.Response.Body.Seek(0, SeekOrigin.Begin);
        string body = new StreamReader(ctx.Response.Body).ReadToEnd();
        body.Should().NotContain("internal-detail");
        body.Should().Contain("An internal error occurred");
    }

    [Fact]
    public async Task Generic_exception_in_development_includes_stack_trace_for_debugging()
    {
        var (mw, ctx) = Build(_ => throw new InvalidOperationException("detail-shown"), isDev: true);

        await mw.InvokeAsync(ctx);

        ctx.Response.Body.Seek(0, SeekOrigin.Begin);
        string body = new StreamReader(ctx.Response.Body).ReadToEnd();
        body.Should().Contain("detail-shown");
    }

    [Fact]
    public async Task OperationCanceled_for_aborted_request_does_not_emit_a_response()
    {
        var (mw, ctx) = Build(c =>
        {
            c.RequestAborted = new CancellationToken(canceled: true);
            throw new OperationCanceledException();
        });

        await mw.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task No_exception_passes_through_cleanly()
    {
        var (mw, ctx) = Build(c => { c.Response.StatusCode = 204; return Task.CompletedTask; });

        await mw.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(204);
    }

    [Fact]
    public async Task DbUpdateConcurrencyException_yields_409_problem_details()
    {
        var (mw, ctx) = Build(_ => throw new Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException(
            "concurrent edit"));

        await mw.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        ctx.Response.ContentType.Should().Be("application/problem+json");
        ctx.Response.Body.Seek(0, SeekOrigin.Begin);
        JsonDocument doc = JsonDocument.Parse(ctx.Response.Body);
        doc.RootElement.GetProperty("status").GetInt32().Should().Be(409);
        doc.RootElement.GetProperty("title").GetString().Should().Be("Conflict");
        doc.RootElement.GetProperty("code").GetString().Should().Be("Concurrency.Conflict");
    }
}
