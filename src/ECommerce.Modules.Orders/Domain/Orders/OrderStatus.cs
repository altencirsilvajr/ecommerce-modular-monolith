namespace ECommerce.Modules.Orders.Domain.Orders;

public enum OrderStatus
{
    Pending = 1,
    AwaitingStockReservation = 2,
    StockReserved = 3,
    AwaitingPayment = 4,
    Confirmed = 5,
    Cancelled = 6,
    Rejected = 7
}
