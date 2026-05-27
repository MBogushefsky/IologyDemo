using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

public sealed class EmailNormalizationTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public EmailNormalizationTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Login_succeeds_with_different_case_than_registration()
    {
        HttpClient client = _factory.CreateClient();
        string token = Guid.NewGuid().ToString("N");
        string registered = $"MiXeD-{token}@Example.COM";
        const string password = "GoodPassword!2025";

        HttpResponseMessage register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email = registered, firstName = "Mix", lastName = "Case", password });
        register.StatusCode.Should().Be(HttpStatusCode.OK);

        // Same canonical email, completely different surface casing.
        string loginEmail = registered.ToUpperInvariant();
        HttpResponseMessage login = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = loginEmail, password });

        login.StatusCode.Should().Be(HttpStatusCode.OK,
            "Email.Create lowercases at value-object boundary so all surface casings resolve to one account");
    }

    [Fact]
    public async Task Duplicate_registration_with_different_case_returns_409()
    {
        HttpClient client = _factory.CreateClient();
        string token = Guid.NewGuid().ToString("N");
        string original = $"case-dup-{token}@example.com";
        const string password = "GoodPassword!2025";

        HttpResponseMessage first = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email = original, firstName = "First", lastName = "User", password });
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        // Attacker tries to register a near-twin to impersonate. Case-folding must reject it.
        string attackerVariant = original.ToUpperInvariant();
        HttpResponseMessage second = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email = attackerVariant, firstName = "Attacker", lastName = "User", password });

        second.StatusCode.Should().Be(HttpStatusCode.Conflict,
            "case variation must not create a parallel account that shares the canonical email");
        string body = await second.Content.ReadAsStringAsync();
        body.Should().Contain("EmailAlreadyInUse");
    }
}
