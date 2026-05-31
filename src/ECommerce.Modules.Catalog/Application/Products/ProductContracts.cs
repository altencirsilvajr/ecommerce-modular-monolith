using ECommerce.Modules.Catalog.Domain.Products;

namespace ECommerce.Modules.Catalog.Application.Products;

public sealed record ProductResponse(
    Guid Id,
    string Name,
    string Description,
    string Sku,
    decimal Price,
    string Currency,
    ProductStatus Status,
    bool CanBePurchased);

public sealed record CreateProductRequest(
    string Name,
    string Description,
    string Sku,
    decimal Price,
    string Currency = "BRL");

public sealed record UpdateProductRequest(
    string Name,
    string Description,
    string Sku,
    decimal Price,
    string Currency = "BRL");

public sealed record ProductListResponse(IReadOnlyCollection<ProductResponse> Products);
