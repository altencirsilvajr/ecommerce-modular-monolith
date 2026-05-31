namespace ECommerce.Shared.Contracts.Catalog;

public sealed record CatalogProductSnapshot(
    Guid Id,
    string Name,
    decimal Price,
    string Currency,
    bool CanBePurchased);
