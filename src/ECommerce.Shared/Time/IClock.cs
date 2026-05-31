namespace ECommerce.Shared.Time;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
