using FluentAssertions;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

public sealed class CorsPolicyTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public CorsPolicyTests(TestWebAppFactory factory) => _factory = factory;

    private const string AllowedOrigin = "http://localhost:4200";

    [Fact]
    public async Task Preflight_from_allowed_origin_returns_matching_Access_Control_Allow_Origin()
    {
        HttpClient client = _factory.CreateClient();

        HttpRequestMessage preflight = new(HttpMethod.Options, new Uri("/api/products", UriKind.Relative));
        preflight.Headers.Add("Origin", AllowedOrigin);
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", "Authorization,Content-Type");

        HttpResponseMessage response = await client.SendAsync(preflight);

        // CORS middleware should echo the request's allowed origin back.
        response.Headers.TryGetValues("Access-Control-Allow-Origin", out IEnumerable<string>? values)
            .Should().BeTrue("the configured origin must be allowed");
        values!.Single().Should().Be(AllowedOrigin);
        response.Headers.TryGetValues("Access-Control-Allow-Credentials", out IEnumerable<string>? creds)
            .Should().BeTrue("AllowCredentials is enabled so the header must be emitted");
        creds!.Single().Should().Be("true");
    }

    [Fact]
    public async Task Preflight_from_disallowed_origin_omits_Access_Control_Allow_Origin()
    {
        HttpClient client = _factory.CreateClient();

        HttpRequestMessage preflight = new(HttpMethod.Options, new Uri("/api/products", UriKind.Relative));
        preflight.Headers.Add("Origin", "https://evil.example.com");
        preflight.Headers.Add("Access-Control-Request-Method", "POST");

        HttpResponseMessage response = await client.SendAsync(preflight);

        // Browser-side enforcement: the absence of Allow-Origin causes the browser to block the
        // request. The server must NOT echo a hostile origin back.
        response.Headers.TryGetValues("Access-Control-Allow-Origin", out _).Should().BeFalse();
    }
}
