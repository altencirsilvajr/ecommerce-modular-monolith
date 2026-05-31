using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.EndToEndTests;

public sealed class ConsumerIdempotencyEndToEndTests
{
    [Fact]
    public async Task Inventory_consumer_should_reserve_stock_only_once_for_duplicate_order_created_event()
    {
        await using var factory = new E2EApiFactory(paymentApproved: true);
        var productId = await CheckoutTestData.SeedProductWithStockAsync(factory, stockQuantity: 5);
        var integrationEvent = new OrderCreatedIntegrationEvent(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "duplicate-consumer-test",
            Guid.NewGuid(),
            Guid.NewGuid(),
            299.90m,
            [
                new OrderCreatedIntegrationEventItem(
                    productId,
                    "Mechanical Keyboard",
                    1,
                    299.90m,
                    "BRL")
            ]);

        using var scope = factory.Services.CreateScope();
        var consumers = scope.ServiceProvider.GetServices<IIntegrationEventConsumer<OrderCreatedIntegrationEvent>>().ToList();
        consumers.Should().ContainSingle();

        await consumers[0].ConsumeAsync(integrationEvent);
        await consumers[0].ConsumeAsync(integrationEvent);

        var inventoryDbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var stock = await inventoryDbContext.StockItems
            .Include(item => item.Reservations)
            .SingleAsync(item => item.ProductId == productId);
        var processedInboxMessages = await inventoryDbContext.InboxMessages
            .Where(message => message.MessageId == integrationEvent.Id && message.Status == InboxMessageStatus.Processed)
            .ToListAsync();

        stock.AvailableQuantity.Should().Be(4);
        stock.ReservedQuantity.Should().Be(1);
        stock.Reservations.Should().ContainSingle();
        processedInboxMessages.Should().ContainSingle();
    }
}
