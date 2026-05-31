namespace ECommerce.Shared.Messaging;

public interface IOutboxMessageStore
{
    Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default);
}
