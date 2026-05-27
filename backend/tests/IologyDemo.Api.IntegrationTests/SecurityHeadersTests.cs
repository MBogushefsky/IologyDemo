using FluentAssertions;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

public sealed class SecurityHeadersTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public SecurityHeadersTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Response_includes_anti_sniffing_header()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(
            new Uri("/api/products", UriKind.Relative));

        response.Headers.TryGetValues("X-Content-Type-Options", out IEnumerable<string>? values)
            .Should().BeTrue("X-Content-Type-Options blocks MIME-sniffing attacks");
        values!.Single().Should().Be("nosniff");
    }

    [Fact]
    public async Task Response_includes_anti_clickjacking_header()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(
            new Uri("/api/products", UriKind.Relative));

        response.Headers.TryGetValues("X-Frame-Options", out IEnumerable<string>? values)
            .Should().BeTrue("X-Frame-Options blocks clickjacking via iframe embedding");
        string frame = values!.Single();
        // NetEscapades default policy emits "Deny" or "SameOrigin" depending on policy chain.
        frame.Should().BeOneOf("Deny", "DENY", "SameOrigin", "SAMEORIGIN");
    }

    [Fact]
    public async Task Response_includes_referrer_policy_header()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(
            new Uri("/api/products", UriKind.Relative));

        response.Headers.TryGetValues("Referrer-Policy", out IEnumerable<string>? values)
            .Should().BeTrue("Referrer-Policy prevents cross-site referrer leakage");
        values!.Single().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Response_omits_Server_header_for_fingerprinting_protection()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(
            new Uri("/api/products", UriKind.Relative));

        // Kestrel `AddServerHeader = false` plus the security-headers `RemoveServerHeader` policy
        // mean no Server header should ever leak the runtime stack version to attackers.
        response.Headers.TryGetValues("Server", out _).Should().BeFalse();
    }
}
