using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace ECommerce.IntegrationTests;

public sealed class ProblemDetailsTests : IClassFixture<TestApiFactory>
{
    private readonly TestApiFactory _factory;

    public ProblemDetailsTests(TestApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Domain_errors_should_return_problem_details()
    {
        using var client = _factory.CreateClient();
        var email = $"problem-{Guid.NewGuid():N}@test.com";
        var request = new
        {
            email,
            password = "Password123!"
        };

        using var firstResponse = await client.PostAsJsonAsync("/api/v1/users/register", request);
        firstResponse.EnsureSuccessStatusCode();

        using var duplicateResponse = await client.PostAsJsonAsync("/api/v1/users/register", request);

        duplicateResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
        duplicateResponse.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var document = JsonDocument.Parse(await duplicateResponse.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("type").GetString().Should().Be("https://httpstatuses.com/409");
        document.RootElement.GetProperty("title").GetString().Should().Be("Users.EmailAlreadyRegistered");
        document.RootElement.GetProperty("status").GetInt32().Should().Be(409);
        document.RootElement.GetProperty("detail").GetString().Should().NotBeNullOrWhiteSpace();
        document.RootElement.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Invalid_requests_should_return_validation_problem_details()
    {
        using var client = _factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/v1/users/register", new
        {
            email = "not-an-email",
            password = "short"
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("status").GetInt32().Should().Be(400);
        document.RootElement.GetProperty("errors").TryGetProperty("Email", out _).Should().BeTrue();
        document.RootElement.GetProperty("errors").TryGetProperty("Password", out _).Should().BeTrue();
    }
}
