using ECommerce.Modules.Catalog.Application.Products;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ECommerce.Api.Pages;

public sealed class CatalogModel : PageModel
{
    private readonly IProductService _productService;

    public CatalogModel(IProductService productService)
    {
        _productService = productService;
    }

    public IReadOnlyCollection<ProductResponse> Products { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Products = (await _productService.GetProductsAsync(cancellationToken)).Products;
    }
}
