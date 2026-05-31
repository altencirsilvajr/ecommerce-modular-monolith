using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Payments.Domain.Payments.Events;

public sealed record PaymentApproved(Guid Id, Guid PaymentId, Guid OrderId, DateTimeOffset OccurredOn) : IDomainEvent;
