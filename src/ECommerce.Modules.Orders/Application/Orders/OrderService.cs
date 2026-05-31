using System.Text.Json;
using ECommerce.Modules.Orders.Domain.Orders;
using ECommerce.Modules.Orders.Infrastructure.Persistence;
using ECommerce.Shared.Contracts.Catalog;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Idempotency;
using ECommerce.Shared.Messaging;
using ECommerce.Shared.Observability;
using ECommerce.Shared.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Orders.Application.Orders;

internal sealed class OrderService : IOrderService
{
    private static readonly Error EmptyOrder = new("Orders.EmptyOrder", "Order must contain at least one item.");
    private static readonly Error ProductNotPurchasable = new("Orders.ProductNotPurchasable", "Product does not exist or cannot be purchased.");
    private static readonly Error OrderNotFound = new("Orders.NotFound", "Order was not found.");
    private static readonly Error Forbidden = new("Orders.Forbidden", "Customer cannot access this order.");
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly OrdersDbContext _dbContext;
    private readonly IProductCatalog _productCatalog;
    private readonly ICorrelationIdAccessor _correlationIdAccessor;

    public OrderService(
        OrdersDbContext dbContext,
        IProductCatalog productCatalog,
        ICorrelationIdAccessor correlationIdAccessor)
    {
        _dbContext = dbContext;
        _productCatalog = productCatalog;
        _correlationIdAccessor = correlationIdAccessor;
    }

    public async Task<Result<OrderResponse>> CreateOrderAsync(Guid customerId, CreateOrderRequest request, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Result.Failure<OrderResponse>(IdempotencyErrors.KeyRequired);
        }

        var requestHash = IdempotencyHasher.Hash(new { customerId, request });
        var existingRecord = await FindIdempotencyRecordAsync(customerId.ToString(), "Orders.CreateOrder", idempotencyKey, cancellationToken);
        if (existingRecord is not null)
        {
            if (existingRecord.RequestHash != requestHash)
            {
                return Result.Failure<OrderResponse>(IdempotencyErrors.PayloadMismatch);
            }

            var existingResponse = JsonSerializer.Deserialize<OrderResponse>(existingRecord.ResponsePayload, SerializerOptions);
            return existingResponse is null
                ? Result.Failure<OrderResponse>(IdempotencyErrors.StoredResponseInvalid)
                : Result.Success(existingResponse);
        }

        if (request.Items.Count == 0)
        {
            return Result.Failure<OrderResponse>(EmptyOrder);
        }

        var orderItems = new List<OrderItem>();
        foreach (var item in request.Items)
        {
            var productResult = await _productCatalog.GetProductForPurchaseAsync(item.ProductId, cancellationToken);
            if (productResult.IsFailure || !productResult.Value.CanBePurchased)
            {
                return Result.Failure<OrderResponse>(ProductNotPurchasable);
            }

            var product = productResult.Value;
            orderItems.Add(OrderItem.Create(
                product.Id,
                product.Name,
                item.Quantity,
                Money.Create(product.Price, product.Currency)));
        }

        var order = Order.Create(new CustomerId(customerId), orderItems);
        var integrationEvent = ToIntegrationEvent(order, _correlationIdAccessor.CorrelationId);

        var response = ToResponse(order);

        _dbContext.Orders.Add(order);
        _dbContext.OutboxMessages.Add(OutboxMessage.Create(
            "Orders",
            nameof(OrderCreatedIntegrationEvent),
            integrationEvent,
            integrationEvent.CorrelationId));
        _dbContext.IdempotencyRecords.Add(IdempotencyRecord.Create(
            customerId.ToString(),
            "Orders.CreateOrder",
            idempotencyKey,
            requestHash,
            JsonSerializer.Serialize(response, SerializerOptions),
            StatusCodes.Status202Accepted,
            DateTimeOffset.UtcNow,
            TimeSpan.FromHours(24)));

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(response);
    }

    public async Task<Result<OrderResponse>> GetOrderAsync(Guid requesterId, Guid orderId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var order = await FindOrderAsync(orderId, asTracking: false, cancellationToken);
        if (order is null)
        {
            return Result.Failure<OrderResponse>(OrderNotFound);
        }

        if (!isAdmin && order.CustomerId.Value != requesterId)
        {
            return Result.Failure<OrderResponse>(Forbidden);
        }

        return Result.Success(ToResponse(order));
    }

    public async Task<OrderListResponse> GetMyOrdersAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var customer = new CustomerId(customerId);
        var orders = await _dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Where(order => order.CustomerId == customer)
            .OrderByDescending(order => order.CreatedAt)
            .Select(order => ToResponse(order))
            .ToListAsync(cancellationToken);

        return new OrderListResponse(orders);
    }

    private Task<Order?> FindOrderAsync(Guid orderId, bool asTracking, CancellationToken cancellationToken)
    {
        var query = _dbContext.Orders
            .Include(order => order.Items)
            .Where(order => order.Id == new OrderId(orderId));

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

    private static OrderResponse ToResponse(Order order)
    {
        return new OrderResponse(
            order.Id.Value,
            order.CustomerId.Value,
            order.Status,
            order.TotalAmount,
            order.CreatedAt,
            order.Items.Select(item => new OrderItemResponse(
                item.ProductId,
                item.ProductName,
                item.Quantity,
                item.UnitPrice.Amount,
                item.UnitPrice.Currency,
                item.LineTotal)).ToList());
    }

    private static OrderCreatedIntegrationEvent ToIntegrationEvent(Order order, string? correlationId)
    {
        return new OrderCreatedIntegrationEvent(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            string.IsNullOrWhiteSpace(correlationId) ? null : correlationId,
            order.Id.Value,
            order.CustomerId.Value,
            order.TotalAmount,
            order.Items.Select(item => new OrderCreatedIntegrationEventItem(
                item.ProductId,
                item.ProductName,
                item.Quantity,
                item.UnitPrice.Amount,
                item.UnitPrice.Currency)).ToList());
    }
}
