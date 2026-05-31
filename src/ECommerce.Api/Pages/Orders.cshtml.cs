using ECommerce.Modules.Orders.Application.Orders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ECommerce.Api.Pages;

public sealed class OrdersModel : PageModel
{
    private readonly IOrderService _orderService;

    public OrdersModel(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [BindProperty(SupportsGet = true)]
    public Guid CustomerId { get; set; }

    public IReadOnlyCollection<OrderResponse> Orders { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (CustomerId == Guid.Empty)
        {
            return;
        }

        Orders = (await _orderService.GetMyOrdersAsync(CustomerId, cancellationToken)).Orders;
    }
}
