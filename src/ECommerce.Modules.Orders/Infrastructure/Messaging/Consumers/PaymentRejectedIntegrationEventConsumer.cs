using ECommerce.Modules.Orders.Domain.Orders;
using ECommerce.Modules.Orders.Infrastructure.Persistence;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Orders.Infrastructure.Messaging.Consumers;

internal sealed class PaymentRejectedIntegrationEventConsumer : IIntegrationEventConsumer<PaymentRejectedIntegrationEvent>
{
    private const string ConsumerName = "Orders.PaymentRejectedIntegrationEventConsumer";
    private readonly OrdersDbContext _dbContext;

    public PaymentRejectedIntegrationEventConsumer(OrdersDbContext dbContext)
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

        var inboxMessage = InboxMessage.Start(integrationEvent.Id, ConsumerName, "Orders");
        _dbContext.InboxMessages.Add(inboxMessage);

        var order = await _dbContext.Orders.SingleOrDefaultAsync(order => order.Id == new OrderId(integrationEvent.OrderId), cancellationToken);
        order?.MarkPaymentRejected(integrationEvent.Reason);

        inboxMessage.MarkProcessed(DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
