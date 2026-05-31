using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Catalog.Domain.Products.Events;

public sealed record ProductPriceChanged(Guid Id, ProductId ProductId, decimal NewPrice, DateTimeOffset OccurredOn) : IDomainEvent;
