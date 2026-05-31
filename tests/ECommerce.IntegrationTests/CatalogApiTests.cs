using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace ECommerce.IntegrationTests;

public sealed class CatalogApiTests : IClassFixture<TestApiFactory>
{
    private readonly TestApiFactory _factory;

    public CatalogApiTests(TestApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Should_reject_product_creation_as_customer()
    {
        using var client = _factory.CreateClient();
        var token = await RegisterCustomerAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.PostAsJsonAsync("/api/v1/catalog/products", new
        {
            name = "Mechanical Keyboard",
            description = "RGB mechanical keyboard",
            sku = $"KEYBOARD-{Guid.NewGuid():N}"[..16],
            price = 299.90m,
            currency = "BRL"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static async Task<string> RegisterCustomerAndGetTokenAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/users/register", new
        {
            email = $"catalog-customer-{Guid.NewGuid():N}@test.com",
            password = "Password123!"
        });

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);

        return document.RootElement.GetProperty("accessToken").GetString()!;
    }
}
