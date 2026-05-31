namespace ECommerce.Shared.Events.Checkout;

public sealed record OrderCreatedIntegrationEvent(
    Guid Id,
    DateTimeOffset OccurredOn,
    string? CorrelationId,
    Guid OrderId,
    Guid CustomerId,
    decimal TotalAmount,
    IReadOnlyCollection<OrderCreatedIntegrationEventItem> Items) : IIntegrationEvent;

public sealed record OrderCreatedIntegrationEventItem(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    string Currency);
