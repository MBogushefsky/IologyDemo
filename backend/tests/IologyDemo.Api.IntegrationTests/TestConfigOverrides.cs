namespace IologyDemo.Api.IntegrationTests;

// Shared in-memory config dictionary used by every integration-test WebApplicationFactory.
// Centralised so the test connection string, JWT signing key, and CORS origin live in exactly
// one place — three factories previously each held their own copy.
internal static class TestConfigOverrides
{
    public const string TestConnectionString =
        "Server=localhost,1433;Database=IologyDemoTest;User Id=sa;Password=IologyDemo!Strong#Password1;TrustServerCertificate=True;Encrypt=True";

    public const string TestSigningKey =
        "test-signing-key-must-be-at-least-32-characters-long-for-hmac-sha256";

    public static Dictionary<string, string?> Build(
        bool rateLimitingEnabled = false,
        bool httpsRedirectionEnabled = false) =>
        new()
        {
            ["ConnectionStrings:Default"] =
                Environment.GetEnvironmentVariable("IOLOGY_TEST_DB") ?? TestConnectionString,
            ["Jwt:SigningKey"] = TestSigningKey,
            ["Jwt:Issuer"] = "https://iology.example/test",
            ["Jwt:Audience"] = "https://iology.example/test/api",
            ["Jwt:AccessTokenLifetimeMinutes"] = "15",
            ["Jwt:RefreshTokenLifetimeDays"] = "14",
            ["Cors:AllowedOrigins:0"] = "http://localhost:4200",
            ["RateLimiting:Enabled"] = rateLimitingEnabled ? "true" : "false",
            ["HttpsRedirection:Enabled"] = httpsRedirectionEnabled ? "true" : "false",
        };
}
