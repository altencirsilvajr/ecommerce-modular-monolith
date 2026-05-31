using ECommerce.Shared.Messaging;
using FluentAssertions;

namespace ECommerce.UnitTests.Messaging;

public sealed class InboxMessageTests
{
    [Fact]
    public void Should_start_inbox_message_as_processing()
    {
        var inboxMessage = InboxMessage.Start(Guid.NewGuid(), "Consumer", "Orders");

        inboxMessage.Status.Should().Be(InboxMessageStatus.Processing);
        inboxMessage.ProcessedOn.Should().BeNull();
    }

    [Fact]
    public void Should_mark_inbox_message_as_processed()
    {
        var inboxMessage = InboxMessage.Start(Guid.NewGuid(), "Consumer", "Orders");
        var processedOn = DateTimeOffset.UtcNow;

        inboxMessage.MarkProcessed(processedOn);

        inboxMessage.Status.Should().Be(InboxMessageStatus.Processed);
        inboxMessage.ProcessedOn.Should().Be(processedOn);
        inboxMessage.Error.Should().BeNull();
    }
}
