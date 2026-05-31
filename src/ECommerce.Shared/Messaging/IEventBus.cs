namespace ECommerce.Shared.Messaging;

public interface IEventBus
{
    Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default);
}
