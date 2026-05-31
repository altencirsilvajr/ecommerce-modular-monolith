using ECommerce.Modules.Payments.Domain.Payments.Events;
using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Payments.Domain.Payments;

public sealed class Payment : AggregateRoot<Guid>
{
    private Payment()
    {
    }

    private Payment(Guid id, Guid orderId, decimal amount)
        : base(id)
    {
        OrderId = orderId;
        Amount = amount;
        Status = PaymentStatus.Pending;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid OrderId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }
    public long Version { get; private set; }

    public static Payment Create(Guid orderId, decimal amount)
    {
        if (orderId == Guid.Empty)
        {
            throw new ArgumentException("Order id is required.", nameof(orderId));
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Payment amount must be greater than zero.");
        }

        var payment = new Payment(Guid.NewGuid(), orderId, decimal.Round(amount, 2));
        payment.Raise(new PaymentCreated(Guid.NewGuid(), payment.Id, payment.OrderId, DateTimeOffset.UtcNow));

        return payment;
    }

    public bool Approve()
    {
        if (Status == PaymentStatus.Approved)
        {
            return false;
        }

        EnsurePending();

        Status = PaymentStatus.Approved;
        ProcessedAt = DateTimeOffset.UtcNow;
        Version++;
        Raise(new PaymentApproved(Guid.NewGuid(), Id, OrderId, DateTimeOffset.UtcNow));

        return true;
    }

    public bool Reject(string reason)
    {
        if (Status == PaymentStatus.Rejected)
        {
            return false;
        }

        EnsurePending();

        Status = PaymentStatus.Rejected;
        ProcessedAt = DateTimeOffset.UtcNow;
        Version++;
        Raise(new PaymentRejected(Guid.NewGuid(), Id, OrderId, reason, DateTimeOffset.UtcNow));

        return true;
    }

    private void EnsurePending()
    {
        if (Status != PaymentStatus.Pending)
        {
            throw new InvalidOperationException($"Payment already has final status {Status}.");
        }
    }
}
