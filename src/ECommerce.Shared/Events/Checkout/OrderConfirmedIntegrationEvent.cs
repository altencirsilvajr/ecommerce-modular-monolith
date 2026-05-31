namespace ECommerce.Shared.Events.Checkout;

public sealed record OrderConfirmedIntegrationEvent(
    Guid Id,
    DateTimeOffset OccurredOn,
    string? CorrelationId,
    Guid OrderId,
    Guid CustomerId,
    decimal TotalAmount) : IIntegrationEvent;
