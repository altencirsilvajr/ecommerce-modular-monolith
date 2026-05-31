namespace ECommerce.Modules.Payments.Application.Payments;

public interface IFakePaymentGateway
{
    Task<FakePaymentResult> ProcessAsync(Guid orderId, decimal amount, CancellationToken cancellationToken = default);
}

public sealed record FakePaymentResult(bool Approved, string Reason);
