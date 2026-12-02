namespace OrderFlow.Inventory.Domain.Stock;

public readonly record struct StockItemId(Guid Value)
{
    public static StockItemId New() => new(Guid.CreateVersion7());
}

public readonly record struct StockReservationId(Guid Value)
{
    public static StockReservationId New() => new(Guid.CreateVersion7());
}