using ECommerce.Modules.Orders.Domain.Orders;
using ECommerce.Modules.Orders.Infrastructure.Persistence;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Orders.Infrastructure.Messaging.Consumers;

internal sealed class StockReservedIntegrationEventConsumer : IIntegrationEventConsumer<StockReservedIntegrationEvent>
{
    private const string ConsumerName = "Orders.StockReservedIntegrationEventConsumer";
    private readonly OrdersDbContext _dbContext;

    public StockReservedIntegrationEventConsumer(OrdersDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task ConsumeAsync(StockReservedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        if (await IsAlreadyProcessedAsync(integrationEvent.Id, cancellationToken))
        {
            return;
        }

        var inboxMessage = InboxMessage.Start(integrationEvent.Id, ConsumerName, "Orders");
        _dbContext.InboxMessages.Add(inboxMessage);

        var order = await FindOrderAsync(integrationEvent.OrderId, cancellationToken);
        order?.MarkStockReserved();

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

    private Task<Order?> FindOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        return _dbContext.Orders.SingleOrDefaultAsync(order => order.Id == new OrderId(orderId), cancellationToken);
    }
}
