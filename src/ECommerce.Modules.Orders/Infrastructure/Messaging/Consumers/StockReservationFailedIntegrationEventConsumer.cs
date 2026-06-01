using ECommerce.Modules.Orders.Domain.Orders;
using ECommerce.Modules.Orders.Infrastructure.Persistence;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Orders.Infrastructure.Messaging.Consumers;

internal sealed class StockReservationFailedIntegrationEventConsumer : IIntegrationEventConsumer<StockReservationFailedIntegrationEvent>
{
    private const string ConsumerName = "Orders.StockReservationFailedIntegrationEventConsumer";
    private readonly OrdersDbContext _dbContext;

    public StockReservationFailedIntegrationEventConsumer(OrdersDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task ConsumeAsync(StockReservationFailedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        if (await _dbContext.InboxMessages.AnyAsync(message =>
                message.MessageId == integrationEvent.Id &&
                message.ConsumerName == ConsumerName &&
                message.Status == InboxMessageStatus.Processed,
                cancellationToken))
        {
            return;
        }

        var inboxMessage = InboxMessage.Start(integrationEvent.Id, ConsumerName, "Orders");
        _dbContext.InboxMessages.Add(inboxMessage);

        var order = await _dbContext.Orders.SingleOrDefaultAsync(order => order.Id == new OrderId(integrationEvent.OrderId), cancellationToken);
        if (order is not null)
        {
            order.MarkStockReservationFailed(integrationEvent.Reason);
            var cancelledEvent = new OrderCancelledIntegrationEvent(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                integrationEvent.CorrelationId,
                order.Id.Value,
                order.CustomerId.Value,
                integrationEvent.Reason);

            _dbContext.OutboxMessages.Add(OutboxMessage.Create(
                "Orders",
                nameof(OrderCancelledIntegrationEvent),
                cancelledEvent,
                integrationEvent.CorrelationId));
        }

        inboxMessage.MarkProcessed(DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
