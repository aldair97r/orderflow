using OrderFlow.BuildingBlocks;

namespace OrderFlow.Inventory.Domain.Stock;

public sealed class StockItem : AggregateRoot<StockItemId>
{
    private StockItem() : base(default) { } // EF Core

    private StockItem(StockItemId id, Guid storeId, Guid productId, int onHand) : base(id)
    {
        StoreId = storeId;
        ProductId = productId;
        OnHand = onHand;
    }

    public Guid StoreId { get; private set; }
    public Guid ProductId { get; private set; }
    public int OnHand { get; private set; }
    public int Reserved { get; private set; }
    public int Available => OnHand - Reserved;

    public static Result<StockItem> Create(Guid storeId, Guid productId, int onHand)
    {
        if (onHand < 0)
            return StockErrors.NegativeOnHand;

        return new StockItem(StockItemId.New(), storeId, productId, onHand);
    }

    public bool CanReserve(int quantity) => quantity > 0 && quantity <= Available;

    public Result Reserve(int quantity)
    {
        if (quantity <= 0)
            return StockErrors.InvalidQuantity;
        if (quantity > Available)
            return StockErrors.Insufficient;

        Reserved += quantity;
        return Result.Success();
    }

    public Result Release(int quantity)
    {
        if (quantity <= 0 || quantity > Reserved)
            return StockErrors.InvalidRelease;

        Reserved -= quantity;
        return Result.Success();
    }
}