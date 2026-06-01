using ECommerce.Modules.Inventory.Application.Stock;
using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Inventory.Infrastructure.Messaging.Consumers;

internal sealed class OrderCreatedIntegrationEventConsumer : IIntegrationEventConsumer<OrderCreatedIntegrationEvent>
{
    private const string ConsumerName = "Inventory.OrderCreatedIntegrationEventConsumer";
    private readonly InventoryDbContext _dbContext;
    private readonly IStockService _stockService;

    public OrderCreatedIntegrationEventConsumer(InventoryDbContext dbContext, IStockService stockService)
    {
        _dbContext = dbContext;
        _stockService = stockService;
    }

    public async Task ConsumeAsync(OrderCreatedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        if (await _dbContext.InboxMessages.AnyAsync(message =>
                message.MessageId == integrationEvent.Id &&
                message.ConsumerName == ConsumerName &&
                message.Status == InboxMessageStatus.Processed,
                cancellationToken))
        {
            return;
        }

        var inboxMessage = InboxMessage.Start(integrationEvent.Id, ConsumerName, "Inventory");
        _dbContext.InboxMessages.Add(inboxMessage);

        var reservationId = integrationEvent.OrderId;
        foreach (var item in integrationEvent.Items)
        {
            var reservation = await _stockService.ReserveStockAsync(
                item.ProductId,
                new ReserveStockRequest(reservationId, item.Quantity),
                cancellationToken);

            if (reservation.IsFailure)
            {
                var failedEvent = new StockReservationFailedIntegrationEvent(
                    Guid.NewGuid(),
                    DateTimeOffset.UtcNow,
                    integrationEvent.CorrelationId,
                    integrationEvent.OrderId,
                    integrationEvent.CustomerId,
                    reservation.Error.Message);

                _dbContext.OutboxMessages.Add(OutboxMessage.Create(
                    "Inventory",
                    nameof(StockReservationFailedIntegrationEvent),
                    failedEvent,
                    integrationEvent.CorrelationId));

                inboxMessage.MarkProcessed(DateTimeOffset.UtcNow);
                await _dbContext.SaveChangesAsync(cancellationToken);
                return;
            }
        }

        var reservedEvent = new StockReservedIntegrationEvent(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            integrationEvent.CorrelationId,
            integrationEvent.OrderId,
            integrationEvent.CustomerId,
            integrationEvent.TotalAmount,
            integrationEvent.Items.Select(item => new StockReservedIntegrationEventItem(item.ProductId, item.Quantity)).ToList());

        _dbContext.OutboxMessages.Add(OutboxMessage.Create(
            "Inventory",
            nameof(StockReservedIntegrationEvent),
            reservedEvent,
            integrationEvent.CorrelationId));

        inboxMessage.MarkProcessed(DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
