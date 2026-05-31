using ECommerce.Modules.Payments.Application.Payments;

namespace ECommerce.Modules.Payments.Infrastructure.Gateway;

internal sealed class FakePaymentGateway : IFakePaymentGateway
{
    public Task<FakePaymentResult> ProcessAsync(Guid orderId, decimal amount, CancellationToken cancellationToken = default)
    {
        var approved = amount < 1_000m && orderId.ToByteArray()[0] % 5 != 0;
        var reason = approved ? "Payment approved by fake gateway." : "Payment rejected by fake gateway.";

        return Task.FromResult(new FakePaymentResult(approved, reason));
    }
}
