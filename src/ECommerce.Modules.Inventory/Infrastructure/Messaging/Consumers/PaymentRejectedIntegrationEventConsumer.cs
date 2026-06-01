using ECommerce.Modules.Inventory.Domain.StockItems;
using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Inventory.Infrastructure.Messaging.Consumers;

internal sealed class PaymentRejectedIntegrationEventConsumer : IIntegrationEventConsumer<PaymentRejectedIntegrationEvent>
{
    private const string ConsumerName = "Inventory.PaymentRejectedIntegrationEventConsumer";
    private readonly InventoryDbContext _dbContext;

    public PaymentRejectedIntegrationEventConsumer(InventoryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task ConsumeAsync(PaymentRejectedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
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

        var stockItems = await _dbContext.StockItems
            .Include(stockItem => stockItem.Reservations)
            .Where(stockItem => stockItem.Reservations.Any(reservation => reservation.Id == integrationEvent.OrderId))
            .ToListAsync(cancellationToken);

        foreach (var stockItem in stockItems)
        {
            var reservation = stockItem.Reservations.SingleOrDefault(item => item.Id == integrationEvent.OrderId);
            if (reservation is not null)
            {
                stockItem.Release(integrationEvent.OrderId, reservation.Quantity);
            }
        }

        inboxMessage.MarkProcessed(DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
