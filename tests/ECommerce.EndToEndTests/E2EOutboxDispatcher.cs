using System.Text.Json;
using ECommerce.Shared.Events;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.EndToEndTests;

internal static class E2EOutboxDispatcher
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static Task DispatchAsync(IServiceProvider serviceProvider, OutboxMessage message, CancellationToken cancellationToken)
    {
        return message.Type switch
        {
            nameof(OrderCreatedIntegrationEvent) => DispatchAsync(serviceProvider, Deserialize<OrderCreatedIntegrationEvent>(message), cancellationToken),
            nameof(StockReservedIntegrationEvent) => DispatchAsync(serviceProvider, Deserialize<StockReservedIntegrationEvent>(message), cancellationToken),
            nameof(StockReservationFailedIntegrationEvent) => DispatchAsync(serviceProvider, Deserialize<StockReservationFailedIntegrationEvent>(message), cancellationToken),
            nameof(PaymentApprovedIntegrationEvent) => DispatchAsync(serviceProvider, Deserialize<PaymentApprovedIntegrationEvent>(message), cancellationToken),
            nameof(PaymentRejectedIntegrationEvent) => DispatchAsync(serviceProvider, Deserialize<PaymentRejectedIntegrationEvent>(message), cancellationToken),
            nameof(OrderConfirmedIntegrationEvent) or nameof(OrderCancelledIntegrationEvent) => Task.CompletedTask,
            _ => throw new InvalidOperationException($"Unknown outbox message type '{message.Type}'.")
        };
    }

    private static async Task DispatchAsync<TEvent>(IServiceProvider serviceProvider, TEvent integrationEvent, CancellationToken cancellationToken)
        where TEvent : IIntegrationEvent
    {
        var consumers = serviceProvider.GetServices<IIntegrationEventConsumer<TEvent>>();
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
