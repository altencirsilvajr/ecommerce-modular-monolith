namespace ECommerce.Shared.Observability;

public interface ICorrelationIdAccessor
{
    string CorrelationId { get; set; }
}
