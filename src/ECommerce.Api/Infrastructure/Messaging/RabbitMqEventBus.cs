using System.Text.Json;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using MassTransit;

namespace ECommerce.Api.Infrastructure.Messaging;

internal sealed class RabbitMqEventBus : IEventBus
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly IPublishEndpoint _publishEndpoint;

    public RabbitMqEventBus(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
    }

    public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        return message.Type switch
        {
            nameof(OrderCreatedIntegrationEvent) => PublishAsync<OrderCreatedIntegrationEvent>(message, cancellationToken),
            nameof(StockReservedIntegrationEvent) => PublishAsync<StockReservedIntegrationEvent>(message, cancellationToken),
            nameof(StockReservationFailedIntegrationEvent) => PublishAsync<StockReservationFailedIntegrationEvent>(message, cancellationToken),
            nameof(PaymentApprovedIntegrationEvent) => PublishAsync<PaymentApprovedIntegrationEvent>(message, cancellationToken),
            nameof(PaymentRejectedIntegrationEvent) => PublishAsync<PaymentRejectedIntegrationEvent>(message, cancellationToken),
            nameof(OrderConfirmedIntegrationEvent) => PublishAsync<OrderConfirmedIntegrationEvent>(message, cancellationToken),
            nameof(OrderCancelledIntegrationEvent) => PublishAsync<OrderCancelledIntegrationEvent>(message, cancellationToken),
            _ => throw new InvalidOperationException($"Unknown outbox message type '{message.Type}'.")
        };
    }

    private Task PublishAsync<TEvent>(OutboxMessage message, CancellationToken cancellationToken)
        where TEvent : class
    {
        var integrationEvent = JsonSerializer.Deserialize<TEvent>(message.Payload, SerializerOptions)
                               ?? throw new InvalidOperationException($"Could not deserialize outbox message '{message.Id}'.");

        return _publishEndpoint.Publish(integrationEvent, cancellationToken);
    }
}
