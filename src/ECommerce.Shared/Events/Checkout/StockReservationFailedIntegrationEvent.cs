namespace ECommerce.Shared.Events.Checkout;

public sealed record StockReservationFailedIntegrationEvent(
    Guid Id,
    DateTimeOffset OccurredOn,
    string? CorrelationId,
    Guid OrderId,
    Guid CustomerId,
    string Reason) : IIntegrationEvent;
