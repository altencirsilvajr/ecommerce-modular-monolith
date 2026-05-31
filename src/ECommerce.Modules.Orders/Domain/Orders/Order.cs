using ECommerce.Modules.Orders.Domain.Orders.Events;
using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Orders.Domain.Orders;

public sealed class Order : AggregateRoot<OrderId>
{
    private readonly List<OrderItem> _items = [];

    private Order()
    {
    }

    private Order(OrderId id, CustomerId customerId, IEnumerable<OrderItem> items)
        : base(id)
    {
        CustomerId = customerId;
        _items.AddRange(items);
        _items.ForEach(item => item.AssignToOrder(id));
        Status = OrderStatus.AwaitingStockReservation;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public CustomerId CustomerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public decimal TotalAmount => _items.Sum(item => item.LineTotal);
    public long Version { get; private set; }

    public static Order Create(CustomerId customerId, IEnumerable<OrderItem> items)
    {
        var itemList = items.ToList();
        if (itemList.Count == 0)
        {
            throw new InvalidOperationException("An order must contain at least one item.");
        }

        var order = new Order(OrderId.New(), customerId, itemList);
        order.Raise(new OrderCreated(Guid.NewGuid(), order.Id, order.CustomerId, DateTimeOffset.UtcNow));

        return order;
    }

    public void MarkStockReserved()
    {
        EnsureStatus(OrderStatus.AwaitingStockReservation);

        Status = OrderStatus.AwaitingPayment;
        Version++;
        Raise(new OrderStockReserved(Guid.NewGuid(), Id, DateTimeOffset.UtcNow));
    }

    public void MarkStockReservationFailed(string reason)
    {
        EnsureStatus(OrderStatus.AwaitingStockReservation);

        Status = OrderStatus.Cancelled;
        Version++;
        Raise(new OrderStockReservationFailed(Guid.NewGuid(), Id, reason, DateTimeOffset.UtcNow));
        Raise(new OrderCancelled(Guid.NewGuid(), Id, reason, DateTimeOffset.UtcNow));
    }

    public void MarkPaymentApproved()
    {
        EnsureStatus(OrderStatus.AwaitingPayment);

        Status = OrderStatus.Confirmed;
        Version++;
        Raise(new OrderPaymentApproved(Guid.NewGuid(), Id, DateTimeOffset.UtcNow));
        Raise(new OrderConfirmed(Guid.NewGuid(), Id, DateTimeOffset.UtcNow));
    }

    public void MarkPaymentRejected(string reason)
    {
        EnsureStatus(OrderStatus.AwaitingPayment);

        Status = OrderStatus.Rejected;
        Version++;
        Raise(new OrderPaymentRejected(Guid.NewGuid(), Id, reason, DateTimeOffset.UtcNow));
    }

    private void EnsureStatus(OrderStatus expected)
    {
        if (Status != expected)
        {
            throw new InvalidOperationException($"Order must be {expected} but was {Status}.");
        }
    }
}
