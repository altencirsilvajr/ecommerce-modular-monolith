namespace ECommerce.Modules.Inventory.Application.Stock;

public sealed record StockItemResponse(
    Guid ProductId,
    int AvailableQuantity,
    int ReservedQuantity,
    long Version,
    DateTimeOffset UpdatedAt);

public sealed record AdjustStockRequest(int Quantity, string Reason);

public sealed record ReserveStockRequest(Guid ReservationId, int Quantity);

public sealed record CompleteReservationRequest(Guid ReservationId, int Quantity);
