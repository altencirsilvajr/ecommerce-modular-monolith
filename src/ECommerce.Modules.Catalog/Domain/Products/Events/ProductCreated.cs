using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Catalog.Domain.Products.Events;

public sealed record ProductCreated(Guid Id, ProductId ProductId, DateTimeOffset OccurredOn) : IDomainEvent;
