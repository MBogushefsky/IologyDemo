using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

public sealed class OrdersAdminBoundaryTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public OrdersAdminBoundaryTests(TestWebAppFactory factory) => _factory = factory;

    private sealed record AuthResponseDto(string AccessToken, string RefreshToken);

    private static async Task<string> CustomerToken(HttpClient client)
    {
        string email = $"order-admin-boundary-{Guid.NewGuid():N}@example.com";
        const string password = "GoodPassword!2025";

        HttpResponseMessage register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email, firstName = "Test", lastName = "User", password });
        register.StatusCode.Should().Be(HttpStatusCode.OK);

        HttpResponseMessage login = await client.PostAsJsonAsync(
            "/api/auth/login", new { email, password });
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        AuthResponseDto tokens = (await login.Content.ReadFromJsonAsync<AuthResponseDto>(Json))!;
        return tokens.AccessToken;
    }

    [Theory]
    [InlineData("confirm")]
    [InlineData("ship")]
    [InlineData("deliver")]
    public async Task Customer_token_is_rejected_with_403_on_admin_order_transition(string action)
    {
        HttpClient client = _factory.CreateClient();
        string token = await CustomerToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Use a syntactically valid but non-existent order id — the auth middleware fires before the
        // handler, so the order's existence is irrelevant for this boundary test.
        Guid orderId = Guid.NewGuid();
        HttpResponseMessage response = await client.PostAsync(
            new Uri($"/api/orders/{orderId}/{action}", UriKind.Relative),
            content: null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden,
            $"the /api/orders/{{id}}/{action} endpoint is admin-only");
    }

    [Fact]
    public async Task Anonymous_request_to_admin_order_transition_returns_401()
    {
        HttpClient client = _factory.CreateClient();

        Guid orderId = Guid.NewGuid();
        HttpResponseMessage response = await client.PostAsync(
            new Uri($"/api/orders/{orderId}/confirm", UriKind.Relative),
            content: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
