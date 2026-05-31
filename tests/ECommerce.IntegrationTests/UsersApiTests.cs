using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace ECommerce.IntegrationTests;

public sealed class UsersApiTests : IClassFixture<TestApiFactory>
{
    private readonly TestApiFactory _factory;

    public UsersApiTests(TestApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Should_register_and_login_user()
    {
        using var client = _factory.CreateClient();
        var email = $"customer-{Guid.NewGuid():N}@test.com";
        var password = "Password123!";

        using var registerResponse = await client.PostAsJsonAsync("/api/v1/users/register", new
        {
            email,
            password
        });

        registerResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var registered = await ReadJsonAsync(registerResponse);
        registered.RootElement.GetProperty("accessToken").GetString().Should().NotBeNullOrWhiteSpace();
        registered.RootElement.GetProperty("refreshToken").GetString().Should().NotBeNullOrWhiteSpace();
        registered.RootElement.GetProperty("user").GetProperty("email").GetString().Should().Be(email);

        using var loginResponse = await client.PostAsJsonAsync("/api/v1/users/login", new
        {
            email,
            password
        });

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var loggedIn = await ReadJsonAsync(loginResponse);
        loggedIn.RootElement.GetProperty("accessToken").GetString().Should().NotBeNullOrWhiteSpace();
        loggedIn.RootElement.GetProperty("user").GetProperty("email").GetString().Should().Be(email);
    }

    [Fact]
    public async Task Should_reject_protected_endpoint_without_token()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/users/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(json);
    }
}
