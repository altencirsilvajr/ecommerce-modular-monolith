using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using ECommerce.Modules.Orders.Domain.Orders;
using ECommerce.Modules.Orders.Infrastructure.Persistence;
using ECommerce.Modules.Payments.Domain.Payments;
using ECommerce.Modules.Payments.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.EndToEndTests;

public sealed class CheckoutEndToEndTests
{
    [Fact]
    public async Task Happy_checkout_should_confirm_order_and_commit_stock()
    {
        await using var factory = new E2EApiFactory(paymentApproved: true);
        using var client = factory.CreateClient();
        var productId = await CheckoutTestData.SeedProductWithStockAsync(factory, stockQuantity: 5);
        var token = await RegisterCustomerAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("Idempotency-Key", $"happy-checkout-{Guid.NewGuid():N}");

        var orderResponse = await client.PostAsJsonAsync("/api/v1/orders/", new
        {
            items = new[]
            {
                new
                {
                    productId,
                    quantity = 1
                }
            }
        });

        orderResponse.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var orderId = await ReadGuidPropertyAsync(orderResponse, "id");

        await factory.PumpOutboxAsync();

        using var scope = factory.Services.CreateScope();
        var ordersDbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var inventoryDbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var paymentsDbContext = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();

        var order = await ordersDbContext.Orders.SingleAsync(order => order.Id == new OrderId(orderId));
        var stock = await inventoryDbContext.StockItems.SingleAsync(item => item.ProductId == productId);
        var payment = await paymentsDbContext.Payments.SingleAsync(payment => payment.OrderId == orderId);

        order.Status.Should().Be(OrderStatus.Confirmed);
        stock.AvailableQuantity.Should().Be(4);
        stock.ReservedQuantity.Should().Be(0);
        payment.Status.Should().Be(PaymentStatus.Approved);
    }

    [Fact]
    public async Task Insufficient_stock_should_cancel_order()
    {
        await using var factory = new E2EApiFactory(paymentApproved: true);
        using var client = factory.CreateClient();
        var productId = await CheckoutTestData.SeedProductWithStockAsync(factory, stockQuantity: 0);
        var token = await RegisterCustomerAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("Idempotency-Key", $"insufficient-stock-{Guid.NewGuid():N}");

        var orderResponse = await client.PostAsJsonAsync("/api/v1/orders/", new
        {
            items = new[]
            {
                new
                {
                    productId,
                    quantity = 1
                }
            }
        });

        orderResponse.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var orderId = await ReadGuidPropertyAsync(orderResponse, "id");

        await factory.PumpOutboxAsync();

        using var scope = factory.Services.CreateScope();
        var ordersDbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var paymentsDbContext = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();

        var order = await ordersDbContext.Orders.SingleAsync(order => order.Id == new OrderId(orderId));
        var paymentExists = await paymentsDbContext.Payments.AnyAsync(payment => payment.OrderId == orderId);

        order.Status.Should().Be(OrderStatus.Cancelled);
        paymentExists.Should().BeFalse();
    }

    [Fact]
    public async Task Rejected_payment_should_reject_order_and_release_stock()
    {
        await using var factory = new E2EApiFactory(paymentApproved: false);
        using var client = factory.CreateClient();
        var productId = await CheckoutTestData.SeedProductWithStockAsync(factory, stockQuantity: 5);
        var token = await RegisterCustomerAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("Idempotency-Key", $"rejected-payment-{Guid.NewGuid():N}");

        var orderResponse = await client.PostAsJsonAsync("/api/v1/orders/", new
        {
            items = new[]
            {
                new
                {
                    productId,
                    quantity = 1
                }
            }
        });

        orderResponse.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var orderId = await ReadGuidPropertyAsync(orderResponse, "id");

        await factory.PumpOutboxAsync();

        using var scope = factory.Services.CreateScope();
        var ordersDbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var inventoryDbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var paymentsDbContext = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();

        var order = await ordersDbContext.Orders.SingleAsync(order => order.Id == new OrderId(orderId));
        var stock = await inventoryDbContext.StockItems.SingleAsync(item => item.ProductId == productId);
        var payment = await paymentsDbContext.Payments.SingleAsync(payment => payment.OrderId == orderId);

        order.Status.Should().Be(OrderStatus.Rejected);
        stock.AvailableQuantity.Should().Be(5);
        stock.ReservedQuantity.Should().Be(0);
        payment.Status.Should().Be(PaymentStatus.Rejected);
    }

    private static async Task<string> RegisterCustomerAndGetTokenAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/v1/users/register", new
        {
            email = $"e2e-customer-{Guid.NewGuid():N}@test.com",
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
