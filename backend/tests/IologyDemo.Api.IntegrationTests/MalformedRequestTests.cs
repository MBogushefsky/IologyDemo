using System.Net;
using System.Text;
using FluentAssertions;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

public sealed class MalformedRequestTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public MalformedRequestTests(TestWebAppFactory factory) => _factory = factory;

    [Theory]
    [InlineData("{")]                            // unterminated
    [InlineData("{ \"email\": ")]                 // truncated mid-pair
    [InlineData("{ \"email\": \"x@y.com\", }")]   // trailing comma — strict System.Text.Json rejects
    [InlineData("not-json-at-all")]
    public async Task Malformed_json_returns_400_problem_details_not_500(string body)
    {
        HttpClient client = _factory.CreateClient();
        StringContent content = new(body, Encoding.UTF8, "application/json");

        HttpResponseMessage response = await client.PostAsync(
            new Uri("/api/auth/register", UriKind.Relative), content);

        // [ApiController] + System.Text.Json convert JsonException into a 400 ProblemDetails
        // response. If a future change removes this behaviour, malformed input would surface as
        // an unhandled 500 — leaking server internals and breaking client error handling.
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType
            .Should().BeOneOf("application/problem+json", "application/json");
    }
}
