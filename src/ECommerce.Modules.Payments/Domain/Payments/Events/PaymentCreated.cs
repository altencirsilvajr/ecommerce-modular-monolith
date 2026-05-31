using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Payments.Domain.Payments.Events;

public sealed record PaymentCreated(Guid Id, Guid PaymentId, Guid OrderId, DateTimeOffset OccurredOn) : IDomainEvent;
