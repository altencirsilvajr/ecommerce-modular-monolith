using ECommerce.Shared.Messaging;
using FluentAssertions;

namespace ECommerce.UnitTests.Messaging;

public sealed class OutboxMessageTests
{
    [Fact]
    public void Should_create_outbox_message_as_pending()
    {
        var outboxMessage = OutboxMessage.Create("Orders", "OrderCreatedIntegrationEvent", new { OrderId = Guid.NewGuid() });

        outboxMessage.Status.Should().Be(OutboxMessageStatus.Pending);
        outboxMessage.Payload.Should().NotBeNullOrWhiteSpace();
        outboxMessage.CorrelationId.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Should_mark_outbox_message_as_processed()
    {
        var outboxMessage = OutboxMessage.Create("Orders", "OrderCreatedIntegrationEvent", new { OrderId = Guid.NewGuid() });
        var processedOn = DateTimeOffset.UtcNow;

        outboxMessage.MarkProcessing();
        outboxMessage.MarkProcessed(processedOn);

        outboxMessage.Status.Should().Be(OutboxMessageStatus.Processed);
        outboxMessage.ProcessedOn.Should().Be(processedOn);
    }
}
