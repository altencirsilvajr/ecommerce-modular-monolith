namespace ECommerce.Shared.Idempotency;

public sealed class IdempotencyRecord
{
    private IdempotencyRecord()
    {
        UserId = string.Empty;
        OperationType = string.Empty;
        IdempotencyKey = string.Empty;
        RequestHash = string.Empty;
        ResponsePayload = string.Empty;
    }

    private IdempotencyRecord(
        Guid id,
        string userId,
        string operationType,
        string idempotencyKey,
        string requestHash,
        string responsePayload,
        int statusCode,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt)
    {
        Id = id;
        UserId = userId;
        OperationType = operationType;
        IdempotencyKey = idempotencyKey;
        RequestHash = requestHash;
        ResponsePayload = responsePayload;
        StatusCode = statusCode;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public Guid Id { get; private set; }
    public string UserId { get; private set; }
    public string OperationType { get; private set; }
    public string IdempotencyKey { get; private set; }
    public string RequestHash { get; private set; }
    public string ResponsePayload { get; private set; }
    public int StatusCode { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }

    public static IdempotencyRecord Create(
        string userId,
        string operationType,
        string idempotencyKey,
        string requestHash,
        string responsePayload,
        int statusCode,
        DateTimeOffset createdAt,
        TimeSpan ttl)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(operationType))
        {
            throw new ArgumentException("Operation type is required.", nameof(operationType));
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new ArgumentException("Idempotency key is required.", nameof(idempotencyKey));
        }

        if (string.IsNullOrWhiteSpace(requestHash))
        {
            throw new ArgumentException("Request hash is required.", nameof(requestHash));
        }

        return new IdempotencyRecord(
            Guid.NewGuid(),
            userId,
            operationType,
            idempotencyKey,
            requestHash,
            responsePayload,
            statusCode,
            createdAt,
            createdAt.Add(ttl));
    }
}
