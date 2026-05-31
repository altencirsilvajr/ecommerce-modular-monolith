using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using MassTransit;

namespace ECommerce.Api.Infrastructure.Messaging;

internal sealed class OrderCreatedMassTransitConsumer : IConsumer<OrderCreatedIntegrationEvent>
{
    private readonly IEnumerable<IIntegrationEventConsumer<OrderCreatedIntegrationEvent>> _consumers;

    public OrderCreatedMassTransitConsumer(IEnumerable<IIntegrationEventConsumer<OrderCreatedIntegrationEvent>> consumers)
    {
        _consumers = consumers;
    }

    public async Task Consume(ConsumeContext<OrderCreatedIntegrationEvent> context)
    {
        foreach (var consumer in _consumers)
        {
            await consumer.ConsumeAsync(context.Message, context.CancellationToken);
        }
    }
}

internal sealed class StockReservedMassTransitConsumer : IConsumer<StockReservedIntegrationEvent>
{
    private readonly IEnumerable<IIntegrationEventConsumer<StockReservedIntegrationEvent>> _consumers;

    public StockReservedMassTransitConsumer(IEnumerable<IIntegrationEventConsumer<StockReservedIntegrationEvent>> consumers)
    {
        _consumers = consumers;
    }

    public async Task Consume(ConsumeContext<StockReservedIntegrationEvent> context)
    {
        foreach (var consumer in _consumers)
        {
            await consumer.ConsumeAsync(context.Message, context.CancellationToken);
        }
    }
}

internal sealed class StockReservationFailedMassTransitConsumer : IConsumer<StockReservationFailedIntegrationEvent>
{
    private readonly IEnumerable<IIntegrationEventConsumer<StockReservationFailedIntegrationEvent>> _consumers;

    public StockReservationFailedMassTransitConsumer(IEnumerable<IIntegrationEventConsumer<StockReservationFailedIntegrationEvent>> consumers)
    {
        _consumers = consumers;
    }

    public async Task Consume(ConsumeContext<StockReservationFailedIntegrationEvent> context)
    {
        foreach (var consumer in _consumers)
        {
            await consumer.ConsumeAsync(context.Message, context.CancellationToken);
        }
    }
}

internal sealed class PaymentApprovedMassTransitConsumer : IConsumer<PaymentApprovedIntegrationEvent>
{
    private readonly IEnumerable<IIntegrationEventConsumer<PaymentApprovedIntegrationEvent>> _consumers;

    public PaymentApprovedMassTransitConsumer(IEnumerable<IIntegrationEventConsumer<PaymentApprovedIntegrationEvent>> consumers)
    {
        _consumers = consumers;
    }

    public async Task Consume(ConsumeContext<PaymentApprovedIntegrationEvent> context)
    {
        foreach (var consumer in _consumers)
        {
            await consumer.ConsumeAsync(context.Message, context.CancellationToken);
        }
    }
}

internal sealed class PaymentRejectedMassTransitConsumer : IConsumer<PaymentRejectedIntegrationEvent>
{
    private readonly IEnumerable<IIntegrationEventConsumer<PaymentRejectedIntegrationEvent>> _consumers;

    public PaymentRejectedMassTransitConsumer(IEnumerable<IIntegrationEventConsumer<PaymentRejectedIntegrationEvent>> consumers)
    {
        _consumers = consumers;
    }

    public async Task Consume(ConsumeContext<PaymentRejectedIntegrationEvent> context)
    {
        foreach (var consumer in _consumers)
        {
            await consumer.ConsumeAsync(context.Message, context.CancellationToken);
        }
    }
}
