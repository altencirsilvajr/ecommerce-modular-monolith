using ECommerce.Shared.Results;

namespace ECommerce.Modules.Catalog.Application.Products;

public interface IProductService
{
    Task<ProductListResponse> GetProductsAsync(CancellationToken cancellationToken = default);
    Task<Result<ProductResponse>> GetProductAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<Result<ProductResponse>> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<Result<ProductResponse>> UpdateProductAsync(Guid productId, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task<Result> ActivateProductAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<Result> DeactivateProductAsync(Guid productId, CancellationToken cancellationToken = default);
}
