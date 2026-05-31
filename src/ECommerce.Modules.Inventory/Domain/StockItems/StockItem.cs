using ECommerce.Modules.Inventory.Domain.StockItems.Events;
using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Inventory.Domain.StockItems;

public sealed class StockItem : AggregateRoot<Guid>
{
    private readonly List<StockReservation> _reservations = [];

    private StockItem()
    {
    }

    private StockItem(Guid productId)
        : base(productId)
    {
        ProductId = productId;
    }

    public Guid ProductId { get; }
    public int AvailableQuantity { get; private set; }
    public int ReservedQuantity { get; private set; }
    public long Version { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public IReadOnlyCollection<StockReservation> Reservations => _reservations.AsReadOnly();

    public static StockItem Create(Guid productId)
    {
        if (productId == Guid.Empty)
        {
            throw new ArgumentException("Product id is required.", nameof(productId));
        }

        return new StockItem(productId);
    }

    public void Adjust(int quantity, string reason)
    {
        if (AvailableQuantity + quantity < 0)
        {
            throw new InvalidOperationException("Stock cannot become negative.");
        }

        AvailableQuantity += quantity;
        Touch();
        Raise(new StockAdjusted(Guid.NewGuid(), ProductId, quantity, reason, DateTimeOffset.UtcNow));
    }

    public bool Reserve(Guid reservationId, int quantity)
    {
        EnsurePositiveQuantity(quantity);

        var existingReservation = _reservations.SingleOrDefault(reservation => reservation.Id == reservationId);
        if (existingReservation is not null)
        {
            return existingReservation.Status is StockReservationStatus.Reserved or StockReservationStatus.Committed;
        }

        if (AvailableQuantity < quantity)
        {
            Raise(new StockReservationFailed(Guid.NewGuid(), ProductId, reservationId, quantity, DateTimeOffset.UtcNow));
            return false;
        }

        AvailableQuantity -= quantity;
        ReservedQuantity += quantity;
        _reservations.Add(StockReservation.Create(reservationId, ProductId, quantity));
        Touch();
        Raise(new StockReserved(Guid.NewGuid(), ProductId, reservationId, quantity, DateTimeOffset.UtcNow));

        return true;
    }

    public void Release(Guid reservationId, int quantity)
    {
        EnsurePositiveQuantity(quantity);

        var reservation = _reservations.SingleOrDefault(existingReservation => existingReservation.Id == reservationId);
        if (reservation is null || reservation.Status != StockReservationStatus.Reserved)
        {
            return;
        }

        if (ReservedQuantity < quantity)
        {
            throw new InvalidOperationException("Cannot release more stock than is reserved.");
        }

        ReservedQuantity -= quantity;
        AvailableQuantity += quantity;
        reservation.Release();
        Touch();
        Raise(new StockReleased(Guid.NewGuid(), ProductId, reservationId, quantity, DateTimeOffset.UtcNow));
    }

    public void Commit(Guid reservationId, int quantity)
    {
        EnsurePositiveQuantity(quantity);

        var reservation = _reservations.SingleOrDefault(existingReservation => existingReservation.Id == reservationId);
        if (reservation is null || reservation.Status != StockReservationStatus.Reserved)
        {
            return;
        }

        if (ReservedQuantity < quantity)
        {
            throw new InvalidOperationException("Cannot commit more stock than is reserved.");
        }

        ReservedQuantity -= quantity;
        reservation.Commit();
        Touch();
        Raise(new StockCommitted(Guid.NewGuid(), ProductId, reservationId, quantity, DateTimeOffset.UtcNow));
    }

    private void Touch()
    {
        Version++;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static void EnsurePositiveQuantity(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }
    }
}
