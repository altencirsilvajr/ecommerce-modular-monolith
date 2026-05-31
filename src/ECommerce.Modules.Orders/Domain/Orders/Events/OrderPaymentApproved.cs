using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Orders.Domain.Orders.Events;

public sealed record OrderPaymentApproved(Guid Id, OrderId OrderId, DateTimeOffset OccurredOn) : IDomainEvent;
