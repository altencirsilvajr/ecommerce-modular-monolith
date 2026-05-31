using ECommerce.Shared.Results;

namespace ECommerce.Shared.Contracts.Catalog;

public interface IProductCatalog
{
    Task<Result<CatalogProductSnapshot>> GetProductForPurchaseAsync(Guid productId, CancellationToken cancellationToken = default);
}
