using FluentValidation;

namespace ECommerce.Modules.Orders.Application.Orders;

internal sealed class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(request => request.Items).NotEmpty();
        RuleForEach(request => request.Items).ChildRules(item =>
        {
            item.RuleFor(request => request.ProductId).NotEmpty();
            item.RuleFor(request => request.Quantity).GreaterThan(0);
        });
    }
}
