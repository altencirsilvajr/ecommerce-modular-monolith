namespace ECommerce.Shared.Events.Checkout;

public sealed record PaymentApprovedIntegrationEvent(
    Guid Id,
    DateTimeOffset OccurredOn,
    string? CorrelationId,
    Guid OrderId,
    decimal Amount) : IIntegrationEvent;
