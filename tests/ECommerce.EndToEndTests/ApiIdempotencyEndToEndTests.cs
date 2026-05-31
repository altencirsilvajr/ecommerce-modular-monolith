using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using ECommerce.Modules.Orders.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace ECommerce.EndToEndTests;

public sealed class ApiIdempotencyEndToEndTests
{
    [Fact]
    public async Task Create_order_should_return_same_order_for_same_idempotency_key_and_payload()
    {
        await using var factory = new E2EApiFactory(paymentApproved: true);
        using var client = factory.CreateClient();
        var productId = await CheckoutTestData.SeedProductWithStockAsync(factory, stockQuantity: 5);
        var token = await RegisterCustomerAndGetTokenAsync(client);
        var idempotencyKey = $"order-idempotency-{Guid.NewGuid():N}";
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var payload = new
        {
            items = new[]
            {
                new
                {
                    productId,
                    quantity = 1
                }
            }
        };

        using var firstRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders/")
        {
            Content = JsonContent.Create(payload)
        };
        firstRequest.Headers.Add("Idempotency-Key", idempotencyKey);

        using var secondRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders/")
        {
            Content = JsonContent.Create(payload)
        };
        secondRequest.Headers.Add("Idempotency-Key", idempotencyKey);

        using var firstResponse = await client.SendAsync(firstRequest);
        using var secondResponse = await client.SendAsync(secondRequest);

        firstResponse.StatusCode.Should().Be(HttpStatusCode.Accepted);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var firstOrderId = await ReadGuidPropertyAsync(firstResponse, "id");
        var secondOrderId = await ReadGuidPropertyAsync(secondResponse, "id");

        using var scope = factory.Services.CreateScope();
        var ordersDbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var orderCount = await ordersDbContext.Orders.CountAsync();

        secondOrderId.Should().Be(firstOrderId);
        orderCount.Should().Be(1);
    }

    [Fact]
    public async Task Create_order_should_reject_same_idempotency_key_with_different_payload()
    {
        await using var factory = new E2EApiFactory(paymentApproved: true);
        using var client = factory.CreateClient();
        var productId = await CheckoutTestData.SeedProductWithStockAsync(factory, stockQuantity: 5);
        var token = await RegisterCustomerAndGetTokenAsync(client);
        var idempotencyKey = $"order-conflict-{Guid.NewGuid():N}";
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var firstRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders/")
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
        firstRequest.Headers.Add("Idempotency-Key", idempotencyKey);

        using var secondRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders/")
        {
            Content = JsonContent.Create(new
            {
                items = new[]
                {
                    new
                    {
                        productId,
                        quantity = 2
                    }
                }
            })
        };
        secondRequest.Headers.Add("Idempotency-Key", idempotencyKey);

        using var firstResponse = await client.SendAsync(firstRequest);
        using var secondResponse = await client.SendAsync(secondRequest);

        firstResponse.StatusCode.Should().Be(HttpStatusCode.Accepted);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Adjust_stock_should_not_apply_same_idempotency_key_twice()
    {
        await using var factory = new E2EApiFactory(paymentApproved: true);
        using var client = factory.CreateClient();
        var productId = Guid.NewGuid();
        var idempotencyKey = $"stock-adjust-{Guid.NewGuid():N}";
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateAdminToken());

        var payload = new
        {
            quantity = 10,
            reason = "Initial stock"
        };

        using var firstRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/inventory/products/{productId}/adjust")
        {
            Content = JsonContent.Create(payload)
        };
        firstRequest.Headers.Add("Idempotency-Key", idempotencyKey);

        using var secondRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/inventory/products/{productId}/adjust")
        {
            Content = JsonContent.Create(payload)
        };
        secondRequest.Headers.Add("Idempotency-Key", idempotencyKey);

        using var firstResponse = await client.SendAsync(firstRequest);
        using var secondResponse = await client.SendAsync(secondRequest);

        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        using var scope = factory.Services.CreateScope();
        var inventoryDbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var stock = await inventoryDbContext.StockItems.SingleAsync(item => item.ProductId == productId);

        stock.AvailableQuantity.Should().Be(10);
        stock.ReservedQuantity.Should().Be(0);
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

    private static async Task<string> RegisterCustomerAndGetTokenAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/v1/users/register", new
        {
            email = $"idempotency-customer-{Guid.NewGuid():N}@test.com",
            password = "Password123!"
        });

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);

        return document.RootElement.GetProperty("accessToken").GetString()!;
    }

    private static async Task<Guid> ReadGuidPropertyAsync(HttpResponseMessage response, string propertyName)
    {
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);

        return document.RootElement.GetProperty(propertyName).GetGuid();
    }
}
