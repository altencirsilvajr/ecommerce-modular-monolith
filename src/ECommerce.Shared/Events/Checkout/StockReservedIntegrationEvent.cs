namespace ECommerce.Shared.Events.Checkout;

public sealed record StockReservedIntegrationEvent(
    Guid Id,
    DateTimeOffset OccurredOn,
    string? CorrelationId,
    Guid OrderId,
    Guid CustomerId,
    decimal TotalAmount,
    IReadOnlyCollection<StockReservedIntegrationEventItem> Items) : IIntegrationEvent;

public sealed record StockReservedIntegrationEventItem(Guid ProductId, int Quantity);
