using ECommerce.Shared.Results;

namespace ECommerce.Shared.Idempotency;

public static class IdempotencyErrors
{
    public static readonly Error KeyRequired = new("Idempotency.KeyRequired", "Idempotency-Key header is required.");
    public static readonly Error PayloadMismatch = new("Idempotency.PayloadMismatch", "Idempotency key was already used with a different request payload.");
    public static readonly Error StoredResponseInvalid = new("Idempotency.StoredResponseInvalid", "Stored idempotent response could not be read.");
}
