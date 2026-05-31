using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Inventory.Domain.StockItems.Events;

public sealed record StockAdjusted(Guid Id, Guid ProductId, int Quantity, string Reason, DateTimeOffset OccurredOn) : IDomainEvent;
