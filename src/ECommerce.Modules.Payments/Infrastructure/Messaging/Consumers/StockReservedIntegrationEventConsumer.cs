using ECommerce.Modules.Payments.Application.Payments;
using ECommerce.Modules.Payments.Domain.Payments;
using ECommerce.Modules.Payments.Infrastructure.Persistence;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Payments.Infrastructure.Messaging.Consumers;

internal sealed class StockReservedIntegrationEventConsumer : IIntegrationEventConsumer<StockReservedIntegrationEvent>
{
    private const string ConsumerName = "Payments.StockReservedIntegrationEventConsumer";
    private readonly PaymentsDbContext _dbContext;
    private readonly IPaymentService _paymentService;

    public StockReservedIntegrationEventConsumer(PaymentsDbContext dbContext, IPaymentService paymentService)
    {
        _dbContext = dbContext;
        _paymentService = paymentService;
    }

    public async Task ConsumeAsync(StockReservedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        if (await _dbContext.InboxMessages.AnyAsync(message =>
                message.MessageId == integrationEvent.Id &&
                message.ConsumerName == ConsumerName &&
                message.Status == InboxMessageStatus.Processed,
                cancellationToken))
        {
            return;
        }

        var inboxMessage = InboxMessage.Start(integrationEvent.Id, ConsumerName, "Payments");
        _dbContext.InboxMessages.Add(inboxMessage);

        var paymentResult = await _paymentService.StartPaymentAsync(
            new StartPaymentRequest(integrationEvent.OrderId, integrationEvent.TotalAmount),
            cancellationToken);

        if (paymentResult.IsSuccess && paymentResult.Value.Status == PaymentStatus.Approved)
        {
            var approvedEvent = new PaymentApprovedIntegrationEvent(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                integrationEvent.CorrelationId,
                integrationEvent.OrderId,
                paymentResult.Value.Amount);

            _dbContext.OutboxMessages.Add(OutboxMessage.Create(
                "Payments",
                nameof(PaymentApprovedIntegrationEvent),
                approvedEvent,
                integrationEvent.CorrelationId));
        }
        else
        {
            var rejectedEvent = new PaymentRejectedIntegrationEvent(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                integrationEvent.CorrelationId,
                integrationEvent.OrderId,
                "Payment rejected by fake gateway.");

            _dbContext.OutboxMessages.Add(OutboxMessage.Create(
                "Payments",
                nameof(PaymentRejectedIntegrationEvent),
                rejectedEvent,
                integrationEvent.CorrelationId));
        }

        inboxMessage.MarkProcessed(DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
