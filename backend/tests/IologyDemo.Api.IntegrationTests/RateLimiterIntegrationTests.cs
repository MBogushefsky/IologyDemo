using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

// Parallel factory with the rate limiter re-enabled. Other tests intentionally disable rate
// limiting via TestWebAppFactory so they can iterate quickly without bumping into the global
// 200/min ceiling; this factory exists purely to exercise the limiter contract itself.
public sealed class RateLimiterEnabledFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(TestConfigOverrides.Build(rateLimitingEnabled: true)));
    }
}

public sealed class RateLimiterIntegrationTests : IClassFixture<RateLimiterEnabledFactory>
{
    private readonly RateLimiterEnabledFactory _factory;

    public RateLimiterIntegrationTests(RateLimiterEnabledFactory factory) => _factory = factory;

    [Fact]
    public async Task Auth_policy_returns_429_after_eleventh_request_within_window()
    {
        // The "auth" policy permits 10 requests per IP per minute. WebApplicationFactory's
        // TestServer reports a single fixed remote IP for all requests in a test run, so they
        // share one partition. The 11th call inside the window must be rejected.
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage? rejection = null;
        for (int i = 0; i < 12; i++)
        {
            HttpResponseMessage response = await client.PostAsJsonAsync(
                "/api/auth/login",
                new { email = $"never-registered-{i}@example.com", password = "irrelevant" });
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                rejection = response;
                break;
            }
        }

        rejection.Should().NotBeNull("the auth policy must throttle brute-force attempts to /api/auth/login");
        // OnRejected handler adds a Retry-After hint and a ProblemDetails body so callers can
        // back off intelligently instead of guessing.
        rejection!.Headers.TryGetValues("Retry-After", out IEnumerable<string>? retry)
            .Should().BeTrue("clients need a Retry-After hint to back off correctly");
        retry!.Single().Should().Be("60");
        // No intermediary may cache a 429 and serve it to a different client after their window resets.
        rejection.Headers.CacheControl?.NoStore.Should().BeTrue();
        string body = await rejection.Content.ReadAsStringAsync();
        body.Should().Contain("Too Many Requests");
        body.Should().Contain("\"status\":429");
    }
}
