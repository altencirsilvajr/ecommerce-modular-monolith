using ECommerce.Modules.Catalog.Domain.Products;
using ECommerce.Modules.Catalog.Infrastructure.Persistence;
using ECommerce.Modules.Inventory.Domain.StockItems;
using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.EndToEndTests;

internal static class CheckoutTestData
{
    public static async Task<Guid> SeedProductWithStockAsync(E2EApiFactory factory, int stockQuantity)
    {
        using var scope = factory.Services.CreateScope();
        var catalogDbContext = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var inventoryDbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();

        var product = Product.Create(
            "Mechanical Keyboard",
            "RGB mechanical keyboard",
            Sku.Create($"SKU-{Guid.NewGuid():N}"[..16]),
            ECommerce.Modules.Catalog.Domain.Products.Money.Create(299.90m, "BRL"));

        var stockItem = StockItem.Create(product.Id.Value);
        if (stockQuantity > 0)
        {
            stockItem.Adjust(stockQuantity, "E2E seed");
        }

        catalogDbContext.Products.Add(product);
        inventoryDbContext.StockItems.Add(stockItem);

        await catalogDbContext.SaveChangesAsync();
        await inventoryDbContext.SaveChangesAsync();

        return product.Id.Value;
    }
}
