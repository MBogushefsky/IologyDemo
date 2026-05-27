using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

public sealed class JwtValidationBoundaryTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public JwtValidationBoundaryTests(TestWebAppFactory factory) => _factory = factory;

    private sealed record AuthResponseDto(string AccessToken, string RefreshToken);

    private static async Task<string> RealAccessToken(HttpClient client)
    {
        string email = $"jwt-boundary-{Guid.NewGuid():N}@example.com";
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

    [Fact]
    public async Task Real_token_with_tampered_signature_is_rejected_with_401()
    {
        HttpClient client = _factory.CreateClient();
        string real = await RealAccessToken(client);

        // JWT shape is header.payload.signature. Flipping any byte of the signature MUST be
        // detected by ValidateIssuerSigningKey. If a future refactor disables signature
        // validation, this test fails immediately.
        //
        // We flip a character mid-signature rather than at the end: 43-char HS256 base64url
        // signatures pack 256 bits into 258 encoded bits, so the last char's tail bits are
        // unused and a flip there might decode to the same bytes. The middle is safe.
        string[] parts = real.Split('.');
        parts.Should().HaveCount(3, "JWS compact serialization is three base64url segments");
        int midIndex = parts[2].Length / 2;
        char original = parts[2][midIndex];
        char flipped = original == 'A' ? 'B' : 'A';
        string tampered = $"{parts[0]}.{parts[1]}.{parts[2][..midIndex]}{flipped}{parts[2][(midIndex + 1)..]}";

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tampered);
        HttpResponseMessage response = await client.GetAsync(
            new Uri("/api/users/me", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        // Per RFC 6750, a 401 from bearer auth must include a WWW-Authenticate challenge with
        // an error attribute so clients can distinguish "no token", "invalid token", and
        // "expired token" without parsing free-text bodies.
        response.Headers.WwwAuthenticate.Should().NotBeEmpty();
        response.Headers.WwwAuthenticate.Single().Scheme.Should().Be("Bearer");
        response.Headers.WwwAuthenticate.Single().Parameter.Should().Contain("invalid_token");
    }

    [Fact]
    public async Task Gibberish_bearer_token_is_rejected_with_401()
    {
        HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", "not.a.real.jwt-just-three-dots-and-junk");

        HttpResponseMessage response = await client.GetAsync(
            new Uri("/api/users/me", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Missing_bearer_prefix_is_rejected_with_401()
    {
        HttpClient client = _factory.CreateClient();
        string real = await RealAccessToken(client);

        // Send the raw JWT as the Authorization value, no `Bearer ` scheme prefix.
        // JwtBearer auth handler should refuse the request, not silently treat it as anonymous.
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", real);
        HttpResponseMessage response = await client.GetAsync(
            new Uri("/api/users/me", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
