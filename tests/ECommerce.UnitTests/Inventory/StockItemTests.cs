using ECommerce.Modules.Inventory.Domain.StockItems;
using FluentAssertions;

namespace ECommerce.UnitTests.Inventory;

public sealed class StockItemTests
{
    [Fact]
    public void Should_adjust_stock()
    {
        var stockItem = StockItem.Create(Guid.NewGuid());

        stockItem.Adjust(10, "Initial stock");

        stockItem.AvailableQuantity.Should().Be(10);
        stockItem.ReservedQuantity.Should().Be(0);
    }

    [Fact]
    public void Should_not_allow_negative_stock()
    {
        var stockItem = StockItem.Create(Guid.NewGuid());

        var act = () => stockItem.Adjust(-1, "Invalid adjustment");

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Should_reserve_stock_when_available()
    {
        var stockItem = StockItem.Create(Guid.NewGuid());
        stockItem.Adjust(5, "Initial stock");

        var reserved = stockItem.Reserve(Guid.NewGuid(), 2);

        reserved.Should().BeTrue();
        stockItem.AvailableQuantity.Should().Be(3);
        stockItem.ReservedQuantity.Should().Be(2);
        stockItem.Reservations.Should().ContainSingle();
    }

    [Fact]
    public void Should_fail_reservation_when_stock_is_insufficient()
    {
        var stockItem = StockItem.Create(Guid.NewGuid());
        stockItem.Adjust(1, "Initial stock");

        var reserved = stockItem.Reserve(Guid.NewGuid(), 2);

        reserved.Should().BeFalse();
        stockItem.AvailableQuantity.Should().Be(1);
        stockItem.ReservedQuantity.Should().Be(0);
    }

    [Fact]
    public void Should_release_reserved_stock()
    {
        var stockItem = StockItem.Create(Guid.NewGuid());
        var reservationId = Guid.NewGuid();
        stockItem.Adjust(5, "Initial stock");
        stockItem.Reserve(reservationId, 2);

        stockItem.Release(reservationId, 2);

        stockItem.AvailableQuantity.Should().Be(5);
        stockItem.ReservedQuantity.Should().Be(0);
        stockItem.Reservations.Single().Status.Should().Be(StockReservationStatus.Released);
    }

    [Fact]
    public void Should_commit_reserved_stock_after_payment_approved()
    {
        var stockItem = StockItem.Create(Guid.NewGuid());
        var reservationId = Guid.NewGuid();
        stockItem.Adjust(5, "Initial stock");
        stockItem.Reserve(reservationId, 2);

        stockItem.Commit(reservationId, 2);

        stockItem.AvailableQuantity.Should().Be(3);
        stockItem.ReservedQuantity.Should().Be(0);
        stockItem.Reservations.Single().Status.Should().Be(StockReservationStatus.Committed);
    }

    [Fact]
    public void Should_not_reserve_same_reservation_twice()
    {
        var stockItem = StockItem.Create(Guid.NewGuid());
        var reservationId = Guid.NewGuid();
        stockItem.Adjust(5, "Initial stock");

        var firstReservation = stockItem.Reserve(reservationId, 2);
        var duplicateReservation = stockItem.Reserve(reservationId, 2);

        firstReservation.Should().BeTrue();
        duplicateReservation.Should().BeTrue();
        stockItem.AvailableQuantity.Should().Be(3);
        stockItem.ReservedQuantity.Should().Be(2);
        stockItem.Reservations.Should().ContainSingle();
    }

    [Fact]
    public void Should_not_oversell_when_more_reservations_than_available_stock_are_requested()
    {
        var stockItem = StockItem.Create(Guid.NewGuid());
        stockItem.Adjust(5, "Initial stock");

        var results = Enumerable.Range(0, 10)
            .Select(_ => stockItem.Reserve(Guid.NewGuid(), 1))
            .ToList();

        results.Count(result => result).Should().Be(5);
        results.Count(result => !result).Should().Be(5);
        stockItem.AvailableQuantity.Should().Be(0);
        stockItem.ReservedQuantity.Should().Be(5);
        stockItem.Reservations.Should().HaveCount(5);
    }

    [Fact]
    public async Task Should_not_oversell_when_concurrent_reservations_are_requested()
    {
        var stockItem = StockItem.Create(Guid.NewGuid());
        var gate = new object();
        var successfulReservations = 0;
        var failedReservations = 0;
        stockItem.Adjust(5, "Initial stock");

        await Parallel.ForEachAsync(Enumerable.Range(0, 10), async (_, _) =>
        {
            await Task.Yield();

            bool reserved;
            lock (gate)
            {
                reserved = stockItem.Reserve(Guid.NewGuid(), 1);
            }

            if (reserved)
            {
                Interlocked.Increment(ref successfulReservations);
            }
            else
            {
                Interlocked.Increment(ref failedReservations);
            }
        });

        successfulReservations.Should().Be(5);
        failedReservations.Should().Be(5);
        stockItem.AvailableQuantity.Should().Be(0);
        stockItem.ReservedQuantity.Should().Be(5);
        stockItem.Reservations.Should().HaveCount(5);
    }
}
