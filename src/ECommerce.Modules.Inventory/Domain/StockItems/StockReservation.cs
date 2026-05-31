using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Inventory.Domain.StockItems;

public sealed class StockReservation : Entity<Guid>
{
    private StockReservation()
    {
    }

    private StockReservation(Guid id, Guid productId, int quantity)
        : base(id)
    {
        ProductId = productId;
        Quantity = quantity;
        Status = StockReservationStatus.Reserved;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }
    public StockReservationStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public static StockReservation Create(Guid reservationId, Guid productId, int quantity)
    {
        if (reservationId == Guid.Empty)
        {
            throw new ArgumentException("Reservation id is required.", nameof(reservationId));
        }

        if (productId == Guid.Empty)
        {
            throw new ArgumentException("Product id is required.", nameof(productId));
        }

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }

        return new StockReservation(reservationId, productId, quantity);
    }

    public void Release()
    {
        Complete(StockReservationStatus.Released);
    }

    public void Commit()
    {
        Complete(StockReservationStatus.Committed);
    }

    private void Complete(StockReservationStatus status)
    {
        if (Status != StockReservationStatus.Reserved)
        {
            return;
        }

        Status = status;
        CompletedAt = DateTimeOffset.UtcNow;
    }
}
