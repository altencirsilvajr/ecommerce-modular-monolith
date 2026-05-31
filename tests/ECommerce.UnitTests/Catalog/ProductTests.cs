using ECommerce.Modules.Catalog.Domain.Products;
using FluentAssertions;

namespace ECommerce.UnitTests.Catalog;

public sealed class ProductTests
{
    [Fact]
    public void Should_create_product_with_valid_price()
    {
        var product = Product.Create("Mechanical Keyboard", "RGB keyboard", Sku.Create("keyboard-001"), Money.Create(299.90m));

        product.Name.Should().Be("Mechanical Keyboard");
        product.Price.Amount.Should().Be(299.90m);
        product.Status.Should().Be(ProductStatus.Active);
        product.DomainEvents.Should().ContainSingle();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Should_not_create_product_with_negative_or_zero_price(decimal amount)
    {
        var act = () => Money.Create(amount);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Should_deactivate_product()
    {
        var product = CreateProduct();

        product.Deactivate();

        product.Status.Should().Be(ProductStatus.Inactive);
        product.CanBePurchased.Should().BeFalse();
    }

    [Fact]
    public void Should_not_allow_inactive_product_to_be_purchased()
    {
        var product = CreateProduct();

        product.Deactivate();

        product.CanBePurchased.Should().BeFalse();
    }

    [Fact]
    public void Should_update_product_details_and_price()
    {
        var product = CreateProduct();

        product.Update("Gaming Mouse", "Wired gaming mouse", Sku.Create("mouse-002"), Money.Create(149.90m));

        product.Name.Should().Be("Gaming Mouse");
        product.Description.Should().Be("Wired gaming mouse");
        product.Sku.Value.Should().Be("MOUSE-002");
        product.Price.Amount.Should().Be(149.90m);
    }

    private static Product CreateProduct()
    {
        return Product.Create("Mouse", "Wireless mouse", Sku.Create("mouse-001"), Money.Create(99.90m));
    }
}
