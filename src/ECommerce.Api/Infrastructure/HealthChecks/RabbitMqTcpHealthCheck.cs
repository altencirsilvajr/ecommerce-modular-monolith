using System.Net.Sockets;
using ECommerce.Api.Infrastructure.Messaging;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace ECommerce.Api.Infrastructure.HealthChecks;

public sealed class RabbitMqTcpHealthCheck(IOptions<RabbitMqOptions> options) : IHealthCheck
{
    private const int AmqpPort = 5672;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);
    private readonly RabbitMqOptions options = options.Value;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(Timeout);

            using var client = new TcpClient();
            await client.ConnectAsync(options.Host, AmqpPort, timeout.Token);

            return HealthCheckResult.Healthy($"RabbitMQ is reachable at {options.Host}:{AmqpPort}.");
        }
        catch (Exception exception) when (exception is SocketException or OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy($"RabbitMQ is not reachable at {options.Host}:{AmqpPort}.", exception);
        }
    }
}
