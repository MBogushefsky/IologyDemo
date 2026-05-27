using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

public sealed class ProductsAdminBoundaryTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public ProductsAdminBoundaryTests(TestWebAppFactory factory) => _factory = factory;

    private sealed record AuthResponseDto(string AccessToken, string RefreshToken);

    private static async Task<string> CustomerToken(HttpClient client)
    {
        string email = $"product-admin-boundary-{Guid.NewGuid():N}@example.com";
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

    public static IEnumerable<object[]> AdminWriteEndpoints()
    {
        Guid id = Guid.NewGuid();
        yield return new object[] { HttpMethod.Put, $"/api/products/{id}", "{\"name\":\"x\",\"description\":\"x\",\"category\":0}" };
        yield return new object[] { HttpMethod.Patch, $"/api/products/{id}/price", "{\"amount\":1,\"currency\":\"USD\"}" };
        yield return new object[] { HttpMethod.Patch, $"/api/products/{id}/stock", "{\"quantity\":1}" };
    }

    [Theory]
    [MemberData(nameof(AdminWriteEndpoints))]
    public async Task Customer_token_is_rejected_with_403_on_product_write(
        HttpMethod method, string path, string jsonBody)
    {
        HttpClient client = _factory.CreateClient();
        string token = await CustomerToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        HttpRequestMessage request = new(method, new Uri(path, UriKind.Relative))
        {
            Content = new StringContent(jsonBody, Encoding.UTF8, "application/json"),
        };
        HttpResponseMessage response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden,
            $"{method} {path} is admin-only and must reject customer-role tokens");
    }

    [Fact]
    public async Task Anonymous_request_to_admin_product_write_returns_401()
    {
        HttpClient client = _factory.CreateClient();

        Guid id = Guid.NewGuid();
        HttpRequestMessage request = new(HttpMethod.Patch, new Uri($"/api/products/{id}/price", UriKind.Relative))
        {
            Content = new StringContent("{\"amount\":1,\"currency\":\"USD\"}", Encoding.UTF8, "application/json"),
        };
        HttpResponseMessage response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
