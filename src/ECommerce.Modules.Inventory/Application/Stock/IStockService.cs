using ECommerce.Shared.Results;

namespace ECommerce.Modules.Inventory.Application.Stock;

public interface IStockService
{
    Task<Result<StockItemResponse>> GetStockAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<Result<StockItemResponse>> AdjustStockAsync(Guid productId, AdjustStockRequest request, string idempotencyKey, string userId, CancellationToken cancellationToken = default);
    Task<Result<StockItemResponse>> ReserveStockAsync(Guid productId, ReserveStockRequest request, CancellationToken cancellationToken = default);
    Task<Result<StockItemResponse>> ReleaseStockAsync(Guid productId, CompleteReservationRequest request, CancellationToken cancellationToken = default);
    Task<Result<StockItemResponse>> CommitStockAsync(Guid productId, CompleteReservationRequest request, CancellationToken cancellationToken = default);
}
