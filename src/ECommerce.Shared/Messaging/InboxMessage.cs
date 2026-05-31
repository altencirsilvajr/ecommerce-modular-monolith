namespace ECommerce.Shared.Messaging;

public sealed class InboxMessage
{
    private InboxMessage()
    {
        ConsumerName = string.Empty;
        ModuleName = string.Empty;
    }

    private InboxMessage(Guid id, string consumerName, string moduleName)
    {
        Id = Guid.NewGuid();
        MessageId = id;
        ConsumerName = consumerName;
        ModuleName = moduleName;
        Status = InboxMessageStatus.Processing;
    }

    public Guid Id { get; private set; }
    public Guid MessageId { get; private set; }
    public string ConsumerName { get; private set; }
    public string ModuleName { get; private set; }
    public DateTimeOffset? ProcessedOn { get; private set; }
    public InboxMessageStatus Status { get; private set; }
    public string? Error { get; private set; }

    public static InboxMessage Start(Guid messageId, string consumerName, string moduleName)
    {
        if (messageId == Guid.Empty)
        {
            throw new ArgumentException("Message id is required.", nameof(messageId));
        }

        if (string.IsNullOrWhiteSpace(consumerName))
        {
            throw new ArgumentException("Consumer name is required.", nameof(consumerName));
        }

        if (string.IsNullOrWhiteSpace(moduleName))
        {
            throw new ArgumentException("Module name is required.", nameof(moduleName));
        }

        return new InboxMessage(messageId, consumerName, moduleName);
    }

    public void MarkProcessed(DateTimeOffset processedOn)
    {
        Status = InboxMessageStatus.Processed;
        ProcessedOn = processedOn;
        Error = null;
    }

    public void MarkFailed(string error)
    {
        Status = InboxMessageStatus.Failed;
        Error = error;
    }
}
