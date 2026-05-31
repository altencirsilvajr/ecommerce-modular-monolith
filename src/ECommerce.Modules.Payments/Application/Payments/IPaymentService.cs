using ECommerce.Shared.Results;

namespace ECommerce.Modules.Payments.Application.Payments;

public interface IPaymentService
{
    Task<Result<PaymentResponse>> GetPaymentByOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Result<PaymentResponse>> StartPaymentAsync(StartPaymentRequest request, CancellationToken cancellationToken = default);
}
