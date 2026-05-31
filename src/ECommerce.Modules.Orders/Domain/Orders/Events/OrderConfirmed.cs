using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Orders.Domain.Orders.Events;

public sealed record OrderConfirmed(Guid Id, OrderId OrderId, DateTimeOffset OccurredOn) : IDomainEvent;
