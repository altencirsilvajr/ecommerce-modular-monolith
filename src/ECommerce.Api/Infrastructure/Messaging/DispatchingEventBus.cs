using System.Text.Json;
using ECommerce.Shared.Events;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;

namespace ECommerce.Api.Infrastructure.Messaging;

internal sealed class DispatchingEventBus : IEventBus
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DispatchingEventBus> _logger;

    public DispatchingEventBus(IServiceProvider serviceProvider, ILogger<DispatchingEventBus> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        switch (message.Type)
        {
            case nameof(OrderCreatedIntegrationEvent):
                await DispatchAsync(Deserialize<OrderCreatedIntegrationEvent>(message), cancellationToken);
                break;
            case nameof(StockReservedIntegrationEvent):
                await DispatchAsync(Deserialize<StockReservedIntegrationEvent>(message), cancellationToken);
                break;
            case nameof(StockReservationFailedIntegrationEvent):
                await DispatchAsync(Deserialize<StockReservationFailedIntegrationEvent>(message), cancellationToken);
                break;
            case nameof(PaymentApprovedIntegrationEvent):
                await DispatchAsync(Deserialize<PaymentApprovedIntegrationEvent>(message), cancellationToken);
                break;
            case nameof(PaymentRejectedIntegrationEvent):
                await DispatchAsync(Deserialize<PaymentRejectedIntegrationEvent>(message), cancellationToken);
                break;
            case nameof(OrderConfirmedIntegrationEvent):
            case nameof(OrderCancelledIntegrationEvent):
                _logger.LogInformation("No local consumers registered for terminal event {MessageType}", message.Type);
                break;
            default:
                throw new InvalidOperationException($"Unknown outbox message type '{message.Type}'.");
        }
    }

    private async Task DispatchAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken)
        where TEvent : IIntegrationEvent
    {
        var consumers = _serviceProvider.GetServices<IIntegrationEventConsumer<TEvent>>().ToList();
        _logger.LogInformation(
            "Dispatching integration event {EventType} {EventId} to {ConsumerCount} consumer(s)",
            typeof(TEvent).Name,
            integrationEvent.Id,
            consumers.Count);

        foreach (var consumer in consumers)
        {
            await consumer.ConsumeAsync(integrationEvent, cancellationToken);
        }
    }

    private static TEvent Deserialize<TEvent>(OutboxMessage message)
    {
        return JsonSerializer.Deserialize<TEvent>(message.Payload, SerializerOptions)
               ?? throw new InvalidOperationException($"Could not deserialize outbox message '{message.Id}'.");
    }
}
