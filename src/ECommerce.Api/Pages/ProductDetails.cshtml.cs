using ECommerce.Modules.Catalog.Application.Products;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ECommerce.Api.Pages;

public sealed class ProductDetailsModel : PageModel
{
    private readonly IProductService _productService;

    public ProductDetailsModel(IProductService productService)
    {
        _productService = productService;
    }

    [BindProperty(SupportsGet = true)]
    public Guid ProductId { get; set; }

    public ProductResponse? Product { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await _productService.GetProductAsync(ProductId, cancellationToken);
        Product = result.IsSuccess ? result.Value : null;
    }
}
