using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Orders.Domain.Orders.Events;

public sealed record OrderCreated(Guid Id, OrderId OrderId, CustomerId CustomerId, DateTimeOffset OccurredOn) : IDomainEvent;
