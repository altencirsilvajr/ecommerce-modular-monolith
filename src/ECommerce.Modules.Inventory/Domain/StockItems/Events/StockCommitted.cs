using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Inventory.Domain.StockItems.Events;

public sealed record StockCommitted(Guid Id, Guid ProductId, Guid ReservationId, int Quantity, DateTimeOffset OccurredOn) : IDomainEvent;
