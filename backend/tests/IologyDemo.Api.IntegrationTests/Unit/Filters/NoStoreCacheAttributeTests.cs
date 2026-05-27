using FluentAssertions;
using IologyDemo.Api.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace IologyDemo.Api.IntegrationTests.Unit.Filters;

public sealed class NoStoreCacheAttributeTests
{
    [Fact]
    public void Sets_no_store_cache_headers_when_result_is_executing()
    {
        DefaultHttpContext httpContext = new();
        ActionContext actionContext = new(httpContext, new RouteData(), new ActionDescriptor());
        ResultExecutingContext context = new(
            actionContext,
            new List<IFilterMetadata>(),
            new EmptyResult(),
            controller: new object());

        NoStoreCacheAttribute attribute = new();
        attribute.OnResultExecuting(context);

        httpContext.Response.Headers[HeaderNames.CacheControl].ToString()
            .Should().Be("no-store, no-cache, must-revalidate");
        httpContext.Response.Headers[HeaderNames.Pragma].ToString().Should().Be("no-cache");
        httpContext.Response.Headers[HeaderNames.Expires].ToString().Should().Be("0");
    }

    [Fact]
    public void Throws_argument_null_when_context_is_null()
    {
        NoStoreCacheAttribute attribute = new();

        Action act = () => attribute.OnResultExecuting(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Overwrites_any_pre_existing_cache_headers_to_close_caching_loopholes()
    {
        DefaultHttpContext httpContext = new();
        httpContext.Response.Headers[HeaderNames.CacheControl] = "public, max-age=3600";
        httpContext.Response.Headers[HeaderNames.Pragma] = "cache";
        httpContext.Response.Headers[HeaderNames.Expires] = "Wed, 21 Oct 2026 07:28:00 GMT";

        ActionContext actionContext = new(httpContext, new RouteData(), new ActionDescriptor());
        ResultExecutingContext context = new(
            actionContext,
            new List<IFilterMetadata>(),
            new EmptyResult(),
            controller: new object());

        new NoStoreCacheAttribute().OnResultExecuting(context);

        httpContext.Response.Headers[HeaderNames.CacheControl].ToString()
            .Should().Be("no-store, no-cache, must-revalidate");
        httpContext.Response.Headers[HeaderNames.Pragma].ToString().Should().Be("no-cache");
        httpContext.Response.Headers[HeaderNames.Expires].ToString().Should().Be("0");
    }
}
