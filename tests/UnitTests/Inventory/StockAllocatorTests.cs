using OrderFlow.Inventory.Domain.Stock;

namespace OrderFlow.UnitTests.Inventory;

public class StockAllocatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Store = Guid.NewGuid();
    private static readonly Guid OrderId = Guid.NewGuid();

    private static Dictionary<Guid, StockItem> Stock(params (Guid ProductId, int OnHand)[] items) =>
        items.ToDictionary(i => i.ProductId, i => StockItem.Create(Store, i.ProductId, i.OnHand).Value);

    [Fact]
    public void Allocate_WhenEverythingIsAvailable_ReservesAllAndRaisesStockReserved()
    {
        var burger = Guid.NewGuid();
        var fries = Guid.NewGuid();
        var stock = Stock((burger, 10), (fries, 10));

        var reservation = StockAllocator.Allocate(OrderId, Store, [new(burger, 2), new(fries, 3)], stock, Now);

        Assert.Equal(ReservationStatus.Reserved, reservation.Status);
        Assert.Equal(2, stock[burger].Reserved);
        Assert.Equal(3, stock[fries].Reserved);
        Assert.IsType<StockReserved>(Assert.Single(reservation.DomainEvents));
    }

    [Fact]
    public void Allocate_WhenOneLineIsShort_ReservesNothing()
    {
        var burger = Guid.NewGuid();
        var soda = Guid.NewGuid();
        var stock = Stock((burger, 10), (soda, 1));

        var reservation = StockAllocator.Allocate(OrderId, Store, [new(burger, 2), new(soda, 5)], stock, Now);

        Assert.Equal(ReservationStatus.Failed, reservation.Status);
        Assert.Equal(0, stock[burger].Reserved); // todo o nada
        Assert.Equal(0, stock[soda].Reserved);
        var failed = Assert.IsType<StockReservationFailed>(Assert.Single(reservation.DomainEvents));
        Assert.Contains(soda.ToString(), failed.Reason);
    }

    [Fact]
    public void Allocate_WhenProductHasNoStockInStore_Fails()
    {
        var reservation = StockAllocator.Allocate(OrderId, Store, [new(Guid.NewGuid(), 1)], Stock(), Now);

        Assert.Equal(ReservationStatus.Failed, reservation.Status);
    }

    [Fact]
    public void Allocate_SumsRepeatedProductsBeforeChecking()
    {
        var burger = Guid.NewGuid();
        var stock = Stock((burger, 5));

        var reservation = StockAllocator.Allocate(OrderId, Store, [new(burger, 3), new(burger, 3)], stock, Now);

        Assert.Equal(ReservationStatus.Failed, reservation.Status);
        Assert.Equal(0, stock[burger].Reserved);
    }
}