using ECommerce.Modules.Payments.Domain.Payments;
using ECommerce.Modules.Payments.Infrastructure.Persistence;
using ECommerce.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Payments.Application.Payments;

internal sealed class PaymentService : IPaymentService
{
    private static readonly Error PaymentNotFound = new("Payments.NotFound", "Payment was not found.");

    private readonly PaymentsDbContext _dbContext;
    private readonly IFakePaymentGateway _gateway;

    public PaymentService(PaymentsDbContext dbContext, IFakePaymentGateway gateway)
    {
        _dbContext = dbContext;
        _gateway = gateway;
    }

    public async Task<Result<PaymentResponse>> GetPaymentByOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var payment = await _dbContext.Payments
            .AsNoTracking()
            .SingleOrDefaultAsync(existingPayment => existingPayment.OrderId == orderId, cancellationToken);

        return payment is null
            ? Result.Failure<PaymentResponse>(PaymentNotFound)
            : Result.Success(ToResponse(payment));
    }

    public async Task<Result<PaymentResponse>> StartPaymentAsync(StartPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var existingPayment = await _dbContext.Payments
            .SingleOrDefaultAsync(payment => payment.OrderId == request.OrderId, cancellationToken);

        if (existingPayment is not null)
        {
            return Result.Success(ToResponse(existingPayment));
        }

        var payment = Payment.Create(request.OrderId, request.Amount);
        var gatewayResult = await _gateway.ProcessAsync(request.OrderId, request.Amount, cancellationToken);

        if (gatewayResult.Approved)
        {
            payment.Approve();
        }
        else
        {
            payment.Reject(gatewayResult.Reason);
        }

        _dbContext.Payments.Add(payment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(ToResponse(payment));
    }

    private static PaymentResponse ToResponse(Payment payment)
    {
        return new PaymentResponse(
            payment.Id,
            payment.OrderId,
            payment.Amount,
            payment.Status,
            payment.CreatedAt,
            payment.ProcessedAt);
    }
}
