using ECommerce.Modules.Orders.Domain.Orders;
using FluentAssertions;

namespace ECommerce.UnitTests.Orders;

public sealed class OrderTests
{
    [Fact]
    public void Should_create_order_with_items()
    {
        var order = CreateOrder();

        order.Items.Should().ContainSingle();
        order.Status.Should().Be(OrderStatus.AwaitingStockReservation);
        order.TotalAmount.Should().Be(199.80m);
    }

    [Fact]
    public void Should_not_create_order_without_items()
    {
        var act = () => Order.Create(CustomerId.New(), []);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Should_capture_product_price_when_order_is_created()
    {
        var productId = Guid.NewGuid();
        var item = OrderItem.Create(productId, "Keyboard", 1, Money.Create(299.90m));

        var order = Order.Create(CustomerId.New(), [item]);

        order.Items.Single().UnitPrice.Amount.Should().Be(299.90m);
    }

    [Fact]
    public void Should_assign_order_id_to_items()
    {
        var order = CreateOrder();

        order.Items.Should().OnlyContain(item => item.OrderId == order.Id);
    }

    [Fact]
    public void Should_move_order_to_stock_reserved()
    {
        var order = CreateOrder();

        order.MarkStockReserved();

        order.Status.Should().Be(OrderStatus.AwaitingPayment);
    }

    [Fact]
    public void Should_cancel_order_when_stock_reservation_fails()
    {
        var order = CreateOrder();

        order.MarkStockReservationFailed("Insufficient stock");

        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public void Should_confirm_order_when_payment_is_approved()
    {
        var order = CreateOrder();
        order.MarkStockReserved();

        order.MarkPaymentApproved();

        order.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public void Should_reject_order_when_payment_is_rejected()
    {
        var order = CreateOrder();
        order.MarkStockReserved();

        order.MarkPaymentRejected("Gateway rejected payment");

        order.Status.Should().Be(OrderStatus.Rejected);
    }

    private static Order CreateOrder()
    {
        var item = OrderItem.Create(Guid.NewGuid(), "Mouse", 2, Money.Create(99.90m));

        return Order.Create(CustomerId.New(), [item]);
    }
}
