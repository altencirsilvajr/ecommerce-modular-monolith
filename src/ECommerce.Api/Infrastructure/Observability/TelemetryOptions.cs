namespace ECommerce.Api.Infrastructure.Observability;

public sealed class TelemetryOptions
{
    public const string SectionName = "Telemetry";

    public string ServiceName { get; init; } = "ECommerce.Api";
    public string? OtlpEndpoint { get; init; }
}
