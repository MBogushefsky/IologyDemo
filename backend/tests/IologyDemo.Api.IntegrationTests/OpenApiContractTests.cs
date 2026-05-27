using System.Net;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

public sealed class OpenApiContractTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public OpenApiContractTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task OpenApi_v1_document_declares_the_bearer_jwt_security_scheme()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(
            new Uri("/openapi/v1.json", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string json = await response.Content.ReadAsStringAsync();
        JsonDocument doc = JsonDocument.Parse(json);

        doc.RootElement.GetProperty("info").GetProperty("title").GetString()
            .Should().Be("IologyDemo API");

        JsonElement schemes = doc.RootElement
            .GetProperty("components")
            .GetProperty("securitySchemes");
        schemes.TryGetProperty("bearerAuth", out JsonElement bearer)
            .Should().BeTrue("OpenAPI consumers and codegen need the JWT scheme to be discoverable");
        bearer.GetProperty("type").GetString().Should().Be("http");
        bearer.GetProperty("scheme").GetString().Should().Be("bearer");
        bearer.GetProperty("bearerFormat").GetString().Should().Be("JWT");
    }

    [Fact]
    public async Task OpenApi_v1_document_includes_paths_for_every_controller()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(
            new Uri("/openapi/v1.json", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        JsonDocument doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        JsonElement paths = doc.RootElement.GetProperty("paths");
        // Spot-check one endpoint per controller — protects against the document transformer
        // dropping operations silently after a future refactor of AddOpenApi.
        paths.TryGetProperty("/api/auth/login", out _).Should().BeTrue();
        paths.TryGetProperty("/api/users/me", out _).Should().BeTrue();
        paths.TryGetProperty("/api/products", out _).Should().BeTrue();
        paths.TryGetProperty("/api/orders", out _).Should().BeTrue();
    }

    [Fact]
    public async Task OpenApi_v1_document_declares_429_on_rate_limited_auth_endpoints()
    {
        // ProducesResponseType(429) is class-level on AuthController so every operation under
        // /api/auth must declare it. Pins the rate-limit metadata that generated clients use.
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(
            new Uri("/openapi/v1.json", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        JsonDocument doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        JsonElement login = doc.RootElement
            .GetProperty("paths")
            .GetProperty("/api/auth/login")
            .GetProperty("post")
            .GetProperty("responses");
        login.TryGetProperty("429", out _)
            .Should().BeTrue("rate-limited endpoints must document 429 so callers can implement backoff");
    }

    [Fact]
    public async Task OpenApi_v1_document_declares_403_on_admin_only_product_writes()
    {
        // ProducesResponseType(403) was added in the admin-boundary fidelity pass. Pins that the
        // admin-only Forbidden response is discoverable from the schema.
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(
            new Uri("/openapi/v1.json", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        JsonDocument doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        JsonElement createProduct = doc.RootElement
            .GetProperty("paths")
            .GetProperty("/api/products")
            .GetProperty("post")
            .GetProperty("responses");
        createProduct.TryGetProperty("403", out _)
            .Should().BeTrue("admin-only endpoints must document 403 in the OpenAPI schema");
    }
}
