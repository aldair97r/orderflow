using OrderFlow.Inventory.Domain.Stock;

namespace OrderFlow.UnitTests.Inventory;

public class StockReservationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Release_WhenReserved_MarksReleasedAndRaisesEvent()
    {
        var reservation = StockReservation.Succeeded(Guid.NewGuid(), Guid.NewGuid(), Now);
        reservation.ClearDomainEvents();

        Assert.True(reservation.Release(Now).IsSuccess);
        Assert.Equal(ReservationStatus.Released, reservation.Status);
        Assert.IsType<StockReleased>(Assert.Single(reservation.DomainEvents));
    }

    [Fact]
    public void Release_Twice_Fails()
    {
        var reservation = StockReservation.Succeeded(Guid.NewGuid(), Guid.NewGuid(), Now);
        reservation.Release(Now);

        Assert.Equal(StockErrors.ReservationNotActive, reservation.Release(Now).Error);
    }

    [Fact]
    public void Tombstone_CannotBeReleasedAndRaisesNoEvents()
    {
        var tombstone = StockReservation.Tombstone(Guid.NewGuid(), Guid.NewGuid(), Now);

        Assert.Empty(tombstone.DomainEvents);
        Assert.True(tombstone.Release(Now).IsFailure);
    }
}