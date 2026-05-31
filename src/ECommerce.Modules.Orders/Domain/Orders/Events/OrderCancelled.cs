using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Orders.Domain.Orders.Events;

public sealed record OrderCancelled(Guid Id, OrderId OrderId, string Reason, DateTimeOffset OccurredOn) : IDomainEvent;
