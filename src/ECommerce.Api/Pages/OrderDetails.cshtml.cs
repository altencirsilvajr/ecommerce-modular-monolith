using ECommerce.Modules.Orders.Application.Orders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ECommerce.Api.Pages;

public sealed class OrderDetailsModel : PageModel
{
    private readonly IOrderService _orderService;

    public OrderDetailsModel(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [BindProperty(SupportsGet = true)]
    public Guid OrderId { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid CustomerId { get; set; }

    public OrderResponse? Order { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (CustomerId == Guid.Empty)
        {
            return;
        }

        var result = await _orderService.GetOrderAsync(CustomerId, OrderId, isAdmin: false, cancellationToken);
        Order = result.IsSuccess ? result.Value : null;
    }
}
