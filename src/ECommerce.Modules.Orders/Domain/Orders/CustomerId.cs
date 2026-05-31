namespace ECommerce.Modules.Orders.Domain.Orders;

public readonly record struct CustomerId(Guid Value)
{
    public static CustomerId New() => new(Guid.NewGuid());
}
