using ECommerce.Modules.Catalog.Domain.Products.Events;
using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Catalog.Domain.Products;

public sealed class Product : AggregateRoot<ProductId>
{
    private Product()
    {
        Name = string.Empty;
        Description = string.Empty;
        Sku = null!;
        Price = null!;
    }

    private Product(ProductId id, string name, string description, Sku sku, Money price)
        : base(id)
    {
        Name = name;
        Description = description;
        Sku = sku;
        Price = price;
        Status = ProductStatus.Active;
    }

    public string Name { get; private set; }
    public string Description { get; private set; }
    public Sku Sku { get; private set; }
    public Money Price { get; private set; }
    public ProductStatus Status { get; private set; }
    public bool CanBePurchased => Status == ProductStatus.Active;

    public static Product Create(string name, string description, Sku sku, Money price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Product name is required.", nameof(name));
        }

        var product = new Product(ProductId.New(), name.Trim(), description.Trim(), sku, price);
        product.Raise(new ProductCreated(Guid.NewGuid(), product.Id, DateTimeOffset.UtcNow));

        return product;
    }

    public void ChangePrice(Money price)
    {
        if (Price == price)
        {
            return;
        }

        Price = price;
        Raise(new ProductPriceChanged(Guid.NewGuid(), Id, Price.Amount, DateTimeOffset.UtcNow));
    }

    public void Update(string name, string description, Sku sku, Money price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Product name is required.", nameof(name));
        }

        Name = name.Trim();
        Description = description.Trim();
        Sku = sku;
        ChangePrice(price);
    }

    public void Activate()
    {
        if (Status == ProductStatus.Active)
        {
            return;
        }

        Status = ProductStatus.Active;
        Raise(new ProductActivated(Guid.NewGuid(), Id, DateTimeOffset.UtcNow));
    }

    public void Deactivate()
    {
        if (Status == ProductStatus.Inactive)
        {
            return;
        }

        Status = ProductStatus.Inactive;
        Raise(new ProductDeactivated(Guid.NewGuid(), Id, DateTimeOffset.UtcNow));
    }
}
