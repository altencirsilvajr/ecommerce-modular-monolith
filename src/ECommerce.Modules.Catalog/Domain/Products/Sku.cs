namespace ECommerce.Modules.Catalog.Domain.Products;

public sealed record Sku
{
    private Sku(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Sku Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("SKU is required.", nameof(value));
        }

        return new Sku(value.Trim().ToUpperInvariant());
    }
}
