using ECommerce.Modules.Inventory.Domain.StockItems;
using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Inventory.Infrastructure.Messaging.Consumers;

internal sealed class PaymentApprovedIntegrationEventConsumer : IIntegrationEventConsumer<PaymentApprovedIntegrationEvent>
{
    private const string ConsumerName = "Inventory.PaymentApprovedIntegrationEventConsumer";
    private readonly InventoryDbContext _dbContext;

    public PaymentApprovedIntegrationEventConsumer(InventoryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task ConsumeAsync(PaymentApprovedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        if (await IsAlreadyProcessedAsync(integrationEvent.Id, cancellationToken))
        {
            return;
        }

        var inboxMessage = InboxMessage.Start(integrationEvent.Id, ConsumerName, "Inventory");
        _dbContext.InboxMessages.Add(inboxMessage);

        var stockItems = await FindStockItemsByReservationAsync(integrationEvent.OrderId, cancellationToken);
        foreach (var stockItem in stockItems)
        {
            var reservation = stockItem.Reservations.SingleOrDefault(item => item.Id == integrationEvent.OrderId);
            if (reservation is not null)
            {
                stockItem.Commit(integrationEvent.OrderId, reservation.Quantity);
            }
        }

        inboxMessage.MarkProcessed(DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private Task<bool> IsAlreadyProcessedAsync(Guid messageId, CancellationToken cancellationToken)
    {
        return _dbContext.InboxMessages.AnyAsync(message =>
            message.MessageId == messageId &&
            message.ConsumerName == ConsumerName &&
            message.Status == InboxMessageStatus.Processed,
            cancellationToken);
    }

    private Task<List<StockItem>> FindStockItemsByReservationAsync(Guid reservationId, CancellationToken cancellationToken)
    {
        return _dbContext.StockItems
            .Include(stockItem => stockItem.Reservations)
            .Where(stockItem => stockItem.Reservations.Any(reservation => reservation.Id == reservationId))
            .ToListAsync(cancellationToken);
    }
}
