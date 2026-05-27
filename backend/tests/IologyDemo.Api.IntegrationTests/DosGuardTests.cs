using System.Net;
using System.Net.Http.Headers;
using System.Text;
using FluentAssertions;
using Xunit;

namespace IologyDemo.Api.IntegrationTests;

public sealed class DosGuardTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public DosGuardTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Oversized_request_body_is_rejected_with_413()
    {
        HttpClient client = _factory.CreateClient();

        // 128 KB JSON, well above the 64 KB application-layer guard.
        string oversized = "{\"junk\":\"" + new string('x', 128 * 1024) + "\"}";
        StringContent content = new(oversized, Encoding.UTF8);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        HttpResponseMessage response = await client.PostAsync(
            new Uri("/api/auth/register", UriKind.Relative), content);

        response.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        string body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("Payload Too Large");
    }
}
