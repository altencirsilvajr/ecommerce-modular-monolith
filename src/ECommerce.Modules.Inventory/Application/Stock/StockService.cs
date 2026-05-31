using System.Text.Json;
using ECommerce.Modules.Inventory.Domain.StockItems;
using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using ECommerce.Shared.Idempotency;
using ECommerce.Shared.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Inventory.Application.Stock;

internal sealed class StockService : IStockService
{
    private static readonly Error StockNotFound = new("Inventory.StockNotFound", "Stock item was not found.");
    private static readonly Error InsufficientStock = new("Inventory.InsufficientStock", "Not enough stock is available.");
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly InventoryDbContext _dbContext;

    public StockService(InventoryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<StockItemResponse>> GetStockAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var stockItem = await FindStockItemAsync(productId, asTracking: false, cancellationToken);

        return stockItem is null
            ? Result.Failure<StockItemResponse>(StockNotFound)
            : Result.Success(ToResponse(stockItem));
    }

    public async Task<Result<StockItemResponse>> AdjustStockAsync(Guid productId, AdjustStockRequest request, string idempotencyKey, string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Result.Failure<StockItemResponse>(IdempotencyErrors.KeyRequired);
        }

        var requestHash = IdempotencyHasher.Hash(new { productId, request });
        var existingRecord = await FindIdempotencyRecordAsync(userId, "Inventory.AdjustStock", idempotencyKey, cancellationToken);
        if (existingRecord is not null)
        {
            if (existingRecord.RequestHash != requestHash)
            {
                return Result.Failure<StockItemResponse>(IdempotencyErrors.PayloadMismatch);
            }

            var existingResponse = JsonSerializer.Deserialize<StockItemResponse>(existingRecord.ResponsePayload, SerializerOptions);
            return existingResponse is null
                ? Result.Failure<StockItemResponse>(IdempotencyErrors.StoredResponseInvalid)
                : Result.Success(existingResponse);
        }

        var stockItem = await FindStockItemAsync(productId, asTracking: true, cancellationToken);
        if (stockItem is null)
        {
            stockItem = StockItem.Create(productId);
            _dbContext.StockItems.Add(stockItem);
        }

        stockItem.Adjust(request.Quantity, request.Reason);
        var response = ToResponse(stockItem);
        _dbContext.IdempotencyRecords.Add(IdempotencyRecord.Create(
            userId,
            "Inventory.AdjustStock",
            idempotencyKey,
            requestHash,
            JsonSerializer.Serialize(response, SerializerOptions),
            StatusCodes.Status200OK,
            DateTimeOffset.UtcNow,
            TimeSpan.FromHours(24)));

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(response);
    }

    public async Task<Result<StockItemResponse>> ReserveStockAsync(Guid productId, ReserveStockRequest request, CancellationToken cancellationToken = default)
    {
        var stockItem = await FindStockItemAsync(productId, asTracking: true, cancellationToken);
        if (stockItem is null)
        {
            return Result.Failure<StockItemResponse>(StockNotFound);
        }

        var reserved = stockItem.Reserve(request.ReservationId, request.Quantity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return reserved
            ? Result.Success(ToResponse(stockItem))
            : Result.Failure<StockItemResponse>(InsufficientStock);
    }

    public async Task<Result<StockItemResponse>> ReleaseStockAsync(Guid productId, CompleteReservationRequest request, CancellationToken cancellationToken = default)
    {
        var stockItem = await FindStockItemAsync(productId, asTracking: true, cancellationToken);
        if (stockItem is null)
        {
            return Result.Failure<StockItemResponse>(StockNotFound);
        }

        stockItem.Release(request.ReservationId, request.Quantity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(ToResponse(stockItem));
    }

    public async Task<Result<StockItemResponse>> CommitStockAsync(Guid productId, CompleteReservationRequest request, CancellationToken cancellationToken = default)
    {
        var stockItem = await FindStockItemAsync(productId, asTracking: true, cancellationToken);
        if (stockItem is null)
        {
            return Result.Failure<StockItemResponse>(StockNotFound);
        }

        stockItem.Commit(request.ReservationId, request.Quantity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(ToResponse(stockItem));
    }

    private Task<StockItem?> FindStockItemAsync(Guid productId, bool asTracking, CancellationToken cancellationToken)
    {
        var query = _dbContext.StockItems
            .Include(stockItem => stockItem.Reservations)
            .Where(stockItem => stockItem.ProductId == productId);

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return query.SingleOrDefaultAsync(cancellationToken);
    }

    private Task<IdempotencyRecord?> FindIdempotencyRecordAsync(
        string userId,
        string operationType,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        return _dbContext.IdempotencyRecords
            .AsNoTracking()
            .SingleOrDefaultAsync(record =>
                record.UserId == userId &&
                record.OperationType == operationType &&
                record.IdempotencyKey == idempotencyKey &&
                record.ExpiresAt > DateTimeOffset.UtcNow,
                cancellationToken);
    }

    private static StockItemResponse ToResponse(StockItem stockItem)
    {
        return new StockItemResponse(
            stockItem.ProductId,
            stockItem.AvailableQuantity,
            stockItem.ReservedQuantity,
            stockItem.Version,
            stockItem.UpdatedAt);
    }
}
