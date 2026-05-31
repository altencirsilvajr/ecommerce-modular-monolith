using ECommerce.Modules.Payments.Domain.Payments;

namespace ECommerce.Modules.Payments.Application.Payments;

public sealed record PaymentResponse(
    Guid Id,
    Guid OrderId,
    decimal Amount,
    PaymentStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ProcessedAt);

public sealed record StartPaymentRequest(Guid OrderId, decimal Amount);
