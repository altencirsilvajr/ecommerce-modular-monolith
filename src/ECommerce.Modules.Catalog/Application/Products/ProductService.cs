using System.Text.Json;
using ECommerce.Modules.Catalog.Domain.Products;
using ECommerce.Modules.Catalog.Infrastructure.Persistence;
using ECommerce.Shared.Contracts.Catalog;
using ECommerce.Shared.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace ECommerce.Modules.Catalog.Application.Products;

internal sealed class ProductService : IProductService, IProductCatalog
{
    private static readonly Error ProductNotFound = new("Catalog.ProductNotFound", "Product was not found.");
    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
    };

    private readonly CatalogDbContext _dbContext;
    private readonly IDistributedCache _cache;

    public ProductService(CatalogDbContext dbContext, IDistributedCache cache)
    {
        _dbContext = dbContext;
        _cache = cache;
    }

    public async Task<ProductListResponse> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        const string cacheKey = "catalog:products:list:1:100";
        var cached = await _cache.GetStringAsync(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return JsonSerializer.Deserialize<ProductListResponse>(cached)!;
        }

        var products = await _dbContext.Products
            .AsNoTracking()
            .OrderBy(product => product.Name)
            .Take(100)
            .Select(product => ToResponse(product))
            .ToListAsync(cancellationToken);

        var response = new ProductListResponse(products);
        await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(response), CacheOptions, cancellationToken);

        return response;
    }

    public async Task<Result<ProductResponse>> GetProductAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var cacheKey = ProductCacheKey(productId);
        var cached = await _cache.GetStringAsync(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return Result.Success(JsonSerializer.Deserialize<ProductResponse>(cached)!);
        }

        var product = await _dbContext.Products
            .AsNoTracking()
            .SingleOrDefaultAsync(existingProduct => existingProduct.Id == new ProductId(productId), cancellationToken);

        if (product is null)
        {
            return Result.Failure<ProductResponse>(ProductNotFound);
        }

        var response = ToResponse(product);
        await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(response), CacheOptions, cancellationToken);

        return Result.Success(response);
    }

    public async Task<Result<CatalogProductSnapshot>> GetProductForPurchaseAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var result = await GetProductAsync(productId, cancellationToken);
        if (result.IsFailure)
        {
            return Result.Failure<CatalogProductSnapshot>(result.Error);
        }

        var product = result.Value;
        return Result.Success(new CatalogProductSnapshot(
            product.Id,
            product.Name,
            product.Price,
            product.Currency,
            product.CanBePurchased));
    }

    public async Task<Result<ProductResponse>> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = Product.Create(
            request.Name,
            request.Description,
            Sku.Create(request.Sku),
            Money.Create(request.Price, request.Currency));

        _dbContext.Products.Add(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateCatalogCacheAsync(product.Id.Value, cancellationToken);

        return Result.Success(ToResponse(product));
    }

    public async Task<Result<ProductResponse>> UpdateProductAsync(Guid productId, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await FindProductAsync(productId, cancellationToken);
        if (product is null)
        {
            return Result.Failure<ProductResponse>(ProductNotFound);
        }

        product.Update(
            request.Name,
            request.Description,
            Sku.Create(request.Sku),
            Money.Create(request.Price, request.Currency));

        await _dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateCatalogCacheAsync(product.Id.Value, cancellationToken);

        return Result.Success(ToResponse(product));
    }

    public async Task<Result> ActivateProductAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var product = await FindProductAsync(productId, cancellationToken);
        if (product is null)
        {
            return Result.Failure(ProductNotFound);
        }

        product.Activate();
        await _dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateCatalogCacheAsync(product.Id.Value, cancellationToken);

        return Result.Success();
    }

    public async Task<Result> DeactivateProductAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var product = await FindProductAsync(productId, cancellationToken);
        if (product is null)
        {
            return Result.Failure(ProductNotFound);
        }

        product.Deactivate();
        await _dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateCatalogCacheAsync(product.Id.Value, cancellationToken);

        return Result.Success();
    }

    private Task<Product?> FindProductAsync(Guid productId, CancellationToken cancellationToken)
    {
        return _dbContext.Products.SingleOrDefaultAsync(product => product.Id == new ProductId(productId), cancellationToken);
    }

    private Task InvalidateCatalogCacheAsync(Guid productId, CancellationToken cancellationToken)
    {
        return Task.WhenAll(
            _cache.RemoveAsync("catalog:products:list:1:100", cancellationToken),
            _cache.RemoveAsync(ProductCacheKey(productId), cancellationToken));
    }

    private static string ProductCacheKey(Guid productId) => $"catalog:products:{productId}";

    private static ProductResponse ToResponse(Product product)
    {
        return new ProductResponse(
            product.Id.Value,
            product.Name,
            product.Description,
            product.Sku.Value,
            product.Price.Amount,
            product.Price.Currency,
            product.Status,
            product.CanBePurchased);
    }
}
