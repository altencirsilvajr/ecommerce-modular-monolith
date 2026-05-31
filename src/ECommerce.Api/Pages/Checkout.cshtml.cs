using ECommerce.Modules.Orders.Application.Orders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ECommerce.Api.Pages;

public sealed class CheckoutModel : PageModel
{
    private readonly IOrderService _orderService;

    public CheckoutModel(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [BindProperty]
    public Guid CustomerId { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid ProductId { get; set; }

    [BindProperty]
    public int Quantity { get; set; } = 1;

    public OrderResponse? Order { get; private set; }
    public string? Error { get; private set; }

    public async Task OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await _orderService.CreateOrderAsync(
            CustomerId,
            new CreateOrderRequest([new CreateOrderItemRequest(ProductId, Quantity)]),
            $"ui-checkout-{CustomerId}-{ProductId}-{Quantity}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
            cancellationToken);

        if (result.IsSuccess)
        {
            Order = result.Value;
        }
        else
        {
            Error = result.Error.Message;
        }
    }
}
