using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

public sealed class SmokeTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public SmokeTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public void Host_should_start()
    {
        HttpClient client = _factory.CreateClient();
        client.Should().NotBeNull();
    }
}
