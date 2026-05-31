using ECommerce.Shared.Results;

namespace ECommerce.Modules.Orders.Application.Orders;

public interface IOrderService
{
    Task<Result<OrderResponse>> CreateOrderAsync(Guid customerId, CreateOrderRequest request, string idempotencyKey, CancellationToken cancellationToken = default);
    Task<Result<OrderResponse>> GetOrderAsync(Guid requesterId, Guid orderId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<OrderListResponse> GetMyOrdersAsync(Guid customerId, CancellationToken cancellationToken = default);
}
