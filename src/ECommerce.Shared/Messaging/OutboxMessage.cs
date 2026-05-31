using System.Text.Json;

namespace ECommerce.Shared.Messaging;

public sealed class OutboxMessage
{
    private OutboxMessage()
    {
        ModuleName = string.Empty;
        Type = string.Empty;
        Payload = string.Empty;
        Headers = "{}";
        CorrelationId = string.Empty;
    }

    private OutboxMessage(
        Guid id,
        string moduleName,
        string type,
        string payload,
        string headers,
        DateTimeOffset occurredOn,
        string correlationId)
    {
        Id = id;
        ModuleName = moduleName;
        Type = type;
        Payload = payload;
        Headers = headers;
        OccurredOn = occurredOn;
        Status = OutboxMessageStatus.Pending;
        CorrelationId = correlationId;
    }

    public Guid Id { get; private set; }
    public string ModuleName { get; private set; }
    public string Type { get; private set; }
    public string Payload { get; private set; }
    public string Headers { get; private set; }
    public DateTimeOffset OccurredOn { get; private set; }
    public DateTimeOffset? ProcessedOn { get; private set; }
    public int RetryCount { get; private set; }
    public OutboxMessageStatus Status { get; private set; }
    public string? Error { get; private set; }
    public string CorrelationId { get; private set; }

    public static OutboxMessage Create<TPayload>(
        string moduleName,
        string type,
        TPayload payload,
        string? correlationId = null,
        IReadOnlyDictionary<string, string>? headers = null)
    {
        if (string.IsNullOrWhiteSpace(moduleName))
        {
            throw new ArgumentException("Module name is required.", nameof(moduleName));
        }

        if (string.IsNullOrWhiteSpace(type))
        {
            throw new ArgumentException("Message type is required.", nameof(type));
        }

        return new OutboxMessage(
            Guid.NewGuid(),
            moduleName,
            type,
            JsonSerializer.Serialize(payload),
            JsonSerializer.Serialize(headers ?? new Dictionary<string, string>()),
            DateTimeOffset.UtcNow,
            correlationId ?? Guid.NewGuid().ToString("N"));
    }

    public void MarkProcessing()
    {
        Status = OutboxMessageStatus.Processing;
        Error = null;
    }

    public void MarkProcessed(DateTimeOffset processedOn)
    {
        Status = OutboxMessageStatus.Processed;
        ProcessedOn = processedOn;
        Error = null;
    }

    public void MarkFailed(string error, int maxRetries)
    {
        RetryCount++;
        Error = error;
        Status = RetryCount >= maxRetries ? OutboxMessageStatus.Failed : OutboxMessageStatus.Pending;
    }
}
