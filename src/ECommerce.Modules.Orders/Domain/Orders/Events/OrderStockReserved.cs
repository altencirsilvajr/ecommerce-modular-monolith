using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Orders.Domain.Orders.Events;

public sealed record OrderStockReserved(Guid Id, OrderId OrderId, DateTimeOffset OccurredOn) : IDomainEvent;
