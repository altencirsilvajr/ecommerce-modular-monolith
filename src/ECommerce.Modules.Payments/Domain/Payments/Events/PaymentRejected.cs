using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Payments.Domain.Payments.Events;

public sealed record PaymentRejected(Guid Id, Guid PaymentId, Guid OrderId, string Reason, DateTimeOffset OccurredOn) : IDomainEvent;
