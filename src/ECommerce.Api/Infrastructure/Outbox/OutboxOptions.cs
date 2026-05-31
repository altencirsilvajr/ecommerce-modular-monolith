namespace ECommerce.Api.Infrastructure.Outbox;

public sealed class OutboxOptions
{
    public const string SectionName = "Outbox";

    public bool Enabled { get; init; } = true;
    public int BatchSize { get; init; } = 20;
    public int MaxRetries { get; init; } = 5;
    public int PollingIntervalSeconds { get; init; } = 5;
}
