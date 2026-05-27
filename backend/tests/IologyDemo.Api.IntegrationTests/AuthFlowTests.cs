using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

public sealed class AuthFlowTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public AuthFlowTests(TestWebAppFactory factory) => _factory = factory;

    private static string UniqueEmail(string prefix) =>
        $"{prefix}-{Guid.NewGuid():N}@example.com";

    private sealed record AuthTokens(string AccessToken, string RefreshToken);
    private sealed record AuthResponseDto(string AccessToken, string RefreshToken);
    private sealed record UserResponse(Guid Id, string Email, string FirstName, string LastName, int Role, int Status);

    private static async Task<AuthTokens> RegisterAndLogin(HttpClient client, string email, string password = "GoodPassword!2025")
    {
        HttpResponseMessage register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email, firstName = "Test", lastName = "User", password });
        register.StatusCode.Should().Be(HttpStatusCode.OK);

        HttpResponseMessage login = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email, password });
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        AuthResponseDto tokens = (await login.Content.ReadFromJsonAsync<AuthResponseDto>(Json))!;
        return new AuthTokens(tokens.AccessToken, tokens.RefreshToken);
    }

    [Fact]
    public async Task Health_live_is_reachable_without_auth()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Health_ready_includes_database_probe()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("database");
    }

    [Fact]
    public async Task Correlation_id_is_echoed_when_provided()
    {
        HttpClient client = _factory.CreateClient();
        const string Trace = "test-trace-abc-123";
        client.DefaultRequestHeaders.Add("X-Correlation-ID", Trace);

        HttpResponseMessage response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        response.Headers.TryGetValues("X-Correlation-ID", out IEnumerable<string>? values).Should().BeTrue();
        values!.Single().Should().Be(Trace);
    }

    [Fact]
    public async Task Correlation_id_is_generated_when_missing()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        response.Headers.TryGetValues("X-Correlation-ID", out IEnumerable<string>? values).Should().BeTrue();
        values!.Single().Should().HaveLength(32);
    }

    [Fact]
    public async Task Full_register_login_me_logout_roundtrip()
    {
        HttpClient client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        string email = UniqueEmail("flow");

        AuthTokens tokens = await RegisterAndLogin(client, email);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        HttpResponseMessage me = await client.GetAsync(new Uri("/api/users/me", UriKind.Relative));
        me.StatusCode.Should().Be(HttpStatusCode.OK);
        UserResponse profile = (await me.Content.ReadFromJsonAsync<UserResponse>(Json))!;
        profile.Email.Should().Be(email);

        HttpResponseMessage logout = await client.PostAsJsonAsync(
            "/api/auth/logout",
            new { refreshToken = tokens.RefreshToken });
        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Logout_revokes_refresh_token_so_subsequent_refresh_is_rejected()
    {
        HttpClient client = _factory.CreateClient();
        string email = UniqueEmail("logout-revoke");

        AuthTokens tokens = await RegisterAndLogin(client, email);

        HttpResponseMessage logout = await client.PostAsJsonAsync(
            "/api/auth/logout",
            new { refreshToken = tokens.RefreshToken });
        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // The post-logout refresh token must be revoked. If logout silently no-ops, this
        // refresh succeeds with 200 — pinning the actual security property, not just the
        // logout endpoint's success-status response.
        HttpResponseMessage afterLogout = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = tokens.RefreshToken });
        afterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            "logout must revoke the refresh token, otherwise sessions cannot be ended");
    }

    [Fact]
    public async Task Logout_is_idempotent_for_unknown_or_already_revoked_tokens()
    {
        HttpClient client = _factory.CreateClient();

        // Fabricated token that no user holds → still returns 204. A client that double-clicks
        // logout (or tab-close + button-press race) must not see 404.
        HttpResponseMessage fabricated = await client.PostAsJsonAsync(
            "/api/auth/logout",
            new { refreshToken = "fabricated-token-not-in-db-" + Guid.NewGuid().ToString("N") });
        fabricated.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Real logout then double-logout: second call still returns 204 because the
        // desired post-state (token not active) is already satisfied.
        string email = UniqueEmail("logout-idempotent");
        AuthTokens tokens = await RegisterAndLogin(client, email);

        HttpResponseMessage first = await client.PostAsJsonAsync(
            "/api/auth/logout", new { refreshToken = tokens.RefreshToken });
        first.StatusCode.Should().Be(HttpStatusCode.NoContent);

        HttpResponseMessage second = await client.PostAsJsonAsync(
            "/api/auth/logout", new { refreshToken = tokens.RefreshToken });
        second.StatusCode.Should().Be(HttpStatusCode.NoContent,
            "logout is idempotent — repeating the call with an already-revoked token returns 204");
    }

    [Fact]
    public async Task Refresh_token_rotation_invalidates_old_token()
    {
        HttpClient client = _factory.CreateClient();
        string email = UniqueEmail("rotate");
        AuthTokens initial = await RegisterAndLogin(client, email);

        HttpResponseMessage refresh1 = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = initial.RefreshToken });
        refresh1.StatusCode.Should().Be(HttpStatusCode.OK);
        AuthResponseDto rotated = (await refresh1.Content.ReadFromJsonAsync<AuthResponseDto>(Json))!;
        rotated.RefreshToken.Should().NotBe(initial.RefreshToken);

        HttpResponseMessage reuseOld = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = initial.RefreshToken });
        reuseOld.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Wrong_password_returns_problem_details_401()
    {
        HttpClient client = _factory.CreateClient();
        string email = UniqueEmail("wrongpass");
        await RegisterAndLogin(client, email);

        HttpResponseMessage badLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email, password = "incorrect-password-12345" });

        badLogin.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        string body = await badLogin.Content.ReadAsStringAsync();
        body.Should().Contain("User.InvalidCredentials");
    }

    [Fact]
    public async Task Five_failed_logins_lock_account()
    {
        HttpClient client = _factory.CreateClient();
        string email = UniqueEmail("lockout");
        await RegisterAndLogin(client, email);

        for (int i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync(
                "/api/auth/login",
                new { email, password = $"wrong-{i}" });
        }

        HttpResponseMessage correctPassword = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email, password = "GoodPassword!2025" });
        correctPassword.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        string body = await correctPassword.Content.ReadAsStringAsync();
        body.Should().Contain("User.LockedOut");
    }

    [Fact]
    public async Task Anonymous_get_me_returns_401()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri("/api/users/me", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Customer_cannot_create_product_403()
    {
        HttpClient client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        string email = UniqueEmail("customer-cant-admin");
        AuthTokens tokens = await RegisterAndLogin(client, email);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/products",
            new
            {
                sku = "TEST-SKU",
                name = "Test",
                description = "x",
                priceAmount = 1m,
                priceCurrency = "USD",
                initialStock = 1,
                category = 0,
            });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_can_list_products()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri("/api/products", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Weak_password_returns_validation_400()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                email = UniqueEmail("weak"),
                firstName = "X",
                lastName = "Y",
                password = "tooshort",
            });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        string body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("Password");
    }

    [Fact]
    public async Task Duplicate_email_returns_409()
    {
        HttpClient client = _factory.CreateClient();
        string email = UniqueEmail("dup");
        await RegisterAndLogin(client, email);

        HttpResponseMessage dup = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email, firstName = "X", lastName = "Y", password = "GoodPassword!2025" });

        dup.StatusCode.Should().Be(HttpStatusCode.Conflict);
        string body = await dup.Content.ReadAsStringAsync();
        body.Should().Contain("EmailAlreadyInUse");
    }
}
