namespace ECommerce.Modules.Orders.Domain.Orders;

public sealed class OrderItem
{
    private OrderItem()
    {
        ProductName = string.Empty;
        UnitPrice = null!;
    }

    private OrderItem(Guid productId, string productName, int quantity, Money unitPrice)
    {
        ProductId = productId;
        ProductName = productName;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public OrderId OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; }
    public int Quantity { get; private set; }
    public Money UnitPrice { get; private set; }
    public decimal LineTotal => UnitPrice.Amount * Quantity;

    public static OrderItem Create(Guid productId, string productName, int quantity, Money unitPrice)
    {
        if (productId == Guid.Empty)
        {
            throw new ArgumentException("Product id is required.", nameof(productId));
        }

        if (string.IsNullOrWhiteSpace(productName))
        {
            throw new ArgumentException("Product name is required.", nameof(productName));
        }

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }

        return new OrderItem(productId, productName.Trim(), quantity, unitPrice);
    }

    internal void AssignToOrder(OrderId orderId)
    {
        OrderId = orderId;
    }
}
