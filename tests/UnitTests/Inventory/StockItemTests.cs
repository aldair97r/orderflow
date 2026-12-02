using OrderFlow.Inventory.Domain.Stock;

namespace OrderFlow.UnitTests.Inventory;

public class StockItemTests
{
    private static StockItem Item(int onHand = 10) => StockItem.Create(Guid.NewGuid(), Guid.NewGuid(), onHand).Value;

    [Fact]
    public void Create_WithNegativeOnHand_Fails()
    {
        Assert.Equal(StockErrors.NegativeOnHand, StockItem.Create(Guid.NewGuid(), Guid.NewGuid(), -1).Error);
    }

    [Fact]
    public void Reserve_WithinAvailable_ReducesAvailable()
    {
        var item = Item(10);

        Assert.True(item.Reserve(4).IsSuccess);
        Assert.Equal(4, item.Reserved);
        Assert.Equal(6, item.Available);
    }

    [Fact]
    public void Reserve_MoreThanAvailable_FailsWithoutChanges()
    {
        var item = Item(3);

        Assert.Equal(StockErrors.Insufficient, item.Reserve(4).Error);
        Assert.Equal(0, item.Reserved);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Reserve_NonPositiveQuantity_Fails(int quantity)
    {
        Assert.Equal(StockErrors.InvalidQuantity, Item().Reserve(quantity).Error);
    }

    [Fact]
    public void Release_ReturnsReservedStock()
    {
        var item = Item(10);
        item.Reserve(4);

        Assert.True(item.Release(3).IsSuccess);
        Assert.Equal(1, item.Reserved);
    }

    [Fact]
    public void Release_MoreThanReserved_Fails()
    {
        var item = Item(10);
        item.Reserve(2);

        Assert.Equal(StockErrors.InvalidRelease, item.Release(3).Error);
        Assert.Equal(2, item.Reserved);
    }
}