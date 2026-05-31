using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.IdentityModel.Tokens;

namespace ECommerce.EndToEndTests;

public sealed class SecurityEndToEndTests
{
    [Fact]
    public async Task Customer_should_not_adjust_stock()
    {
        await using var factory = new E2EApiFactory();
        using var client = factory.CreateClient();
        var customerToken = await RegisterCustomerAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/inventory/products/{Guid.NewGuid()}/adjust")
        {
            Content = JsonContent.Create(new
            {
                quantity = 10,
                reason = "Unauthorized adjustment"
            })
        };
        request.Headers.Add("Idempotency-Key", $"forbidden-stock-{Guid.NewGuid():N}");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Customer_should_not_read_another_customers_order()
    {
        await using var factory = new E2EApiFactory();
        using var ownerClient = factory.CreateClient();
        using var otherClient = factory.CreateClient();
        var productId = await CheckoutTestData.SeedProductWithStockAsync(factory, stockQuantity: 3);
        var ownerToken = await RegisterCustomerAndGetTokenAsync(ownerClient);
        var otherToken = await RegisterCustomerAndGetTokenAsync(otherClient);
        ownerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);
        otherClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", otherToken);
        var orderId = await CreateOrderAsync(ownerClient, productId);

        using var response = await otherClient.GetAsync($"/api/v1/orders/{orderId}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("title").GetString().Should().Be("Orders.Forbidden");
    }

    [Fact]
    public async Task Admin_should_read_customer_order()
    {
        await using var factory = new E2EApiFactory();
        using var customerClient = factory.CreateClient();
        using var adminClient = factory.CreateClient();
        var productId = await CheckoutTestData.SeedProductWithStockAsync(factory, stockQuantity: 3);
        var customerToken = await RegisterCustomerAndGetTokenAsync(customerClient);
        customerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateAdminToken());
        var orderId = await CreateOrderAsync(customerClient, productId);

        using var response = await adminClient.GetAsync($"/api/v1/orders/{orderId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("id").GetGuid().Should().Be(orderId);
    }

    private static async Task<Guid> CreateOrderAsync(HttpClient client, Guid productId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders/")
        {
            Content = JsonContent.Create(new
            {
                items = new[]
                {
                    new
                    {
                        productId,
                        quantity = 1
                    }
                }
            })
        };
        request.Headers.Add("Idempotency-Key", $"security-order-{Guid.NewGuid():N}");

        using var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<string> RegisterCustomerAndGetTokenAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/users/register", new
        {
            email = $"security-customer-{Guid.NewGuid():N}@test.com",
            password = "Password123!"
        });

        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return document.RootElement.GetProperty("accessToken").GetString()!;
    }

    private static string CreateAdminToken()
    {
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("development-signing-key-change-me-please"));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var userId = Guid.NewGuid().ToString();
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId),
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(JwtRegisteredClaimNames.Email, "admin@test.com"),
            new Claim(ClaimTypes.Role, "Admin"),
            new Claim("role", "Admin")
        };
        var token = new JwtSecurityToken(
            issuer: "ecommerce",
            audience: "ecommerce",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
