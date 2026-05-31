using ECommerce.Modules.Payments.Domain.Payments;
using FluentAssertions;

namespace ECommerce.UnitTests.Payments;

public sealed class PaymentTests
{
    [Fact]
    public void Should_create_pending_payment()
    {
        var payment = Payment.Create(Guid.NewGuid(), 199.90m);

        payment.Status.Should().Be(PaymentStatus.Pending);
        payment.Amount.Should().Be(199.90m);
    }

    [Fact]
    public void Should_approve_payment()
    {
        var payment = Payment.Create(Guid.NewGuid(), 199.90m);

        var processed = payment.Approve();

        processed.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Approved);
        payment.ProcessedAt.Should().NotBeNull();
    }

    [Fact]
    public void Should_reject_payment()
    {
        var payment = Payment.Create(Guid.NewGuid(), 199.90m);

        var processed = payment.Reject("Insufficient funds");

        processed.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Rejected);
        payment.ProcessedAt.Should().NotBeNull();
    }

    [Fact]
    public void Should_not_process_same_payment_twice()
    {
        var payment = Payment.Create(Guid.NewGuid(), 199.90m);
        payment.Approve();

        var secondAttempt = payment.Approve();

        secondAttempt.Should().BeFalse();
        payment.Status.Should().Be(PaymentStatus.Approved);
    }
}
