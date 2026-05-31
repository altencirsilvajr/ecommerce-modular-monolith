using FluentValidation;

namespace ECommerce.Modules.Inventory.Application.Stock;

internal sealed class AdjustStockRequestValidator : AbstractValidator<AdjustStockRequest>
{
    public AdjustStockRequestValidator()
    {
        RuleFor(request => request.Quantity).NotEqual(0);
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(500);
    }
}
