namespace ECommerce.Shared.Events.Checkout;

public sealed record PaymentRejectedIntegrationEvent(
    Guid Id,
    DateTimeOffset OccurredOn,
    string? CorrelationId,
    Guid OrderId,
    string Reason) : IIntegrationEvent;
