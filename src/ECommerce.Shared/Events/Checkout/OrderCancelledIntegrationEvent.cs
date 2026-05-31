namespace ECommerce.Shared.Events.Checkout;

public sealed record OrderCancelledIntegrationEvent(
    Guid Id,
    DateTimeOffset OccurredOn,
    string? CorrelationId,
    Guid OrderId,
    Guid CustomerId,
    string Reason) : IIntegrationEvent;
