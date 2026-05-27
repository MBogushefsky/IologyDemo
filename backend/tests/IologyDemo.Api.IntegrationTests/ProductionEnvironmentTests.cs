using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

// Mirrors TestWebAppFactory but boots the host with Environment=Production so the prod-only
// behaviours of Program.cs (HSTS, OpenAPI gating, error-detail hiding) are exercised.
public sealed class ProductionLikeFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment("Production");
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(TestConfigOverrides.Build()));
    }
}

public sealed class ProductionEnvironmentTests : IClassFixture<ProductionLikeFactory>
{
    private readonly ProductionLikeFactory _factory;

    public ProductionEnvironmentTests(ProductionLikeFactory factory) => _factory = factory;

    [Fact]
    public async Task OpenAPI_document_is_not_served_in_production()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(
            new Uri("/openapi/v1.json", UriKind.Relative));

        // Program.cs gates MapOpenApi behind IsDevelopment(). Exposing the internal schema in
        // production is a conservative default operators rely on; if the gate is removed, this
        // test catches it.
        response.StatusCode.Should().Be(HttpStatusCode.NotFound,
            "/openapi/v1.json must be Development-only");
    }

}
