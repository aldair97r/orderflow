namespace OrderFlow.Inventory.Domain.Stock;

public sealed record StockRequest(Guid ProductId, int Quantity);

public static class StockAllocator
{
    public static StockReservation Allocate(
        Guid orderId,
        Guid storeId,
        IReadOnlyCollection<StockRequest> requests,
        IReadOnlyDictionary<Guid, StockItem> stock,
        DateTimeOffset now)
    {
        // Un pedido puede repetir producto en varias líneas: se suma antes de comprobar.
        var totals = requests.GroupBy(r => r.ProductId).ToDictionary(g => g.Key, g => g.Sum(r => r.Quantity));

        var shortProducts = totals
            .Where(t => !stock.TryGetValue(t.Key, out var item) || !item.CanReserve(t.Value))
            .Select(t => t.Key)
            .ToList();

        if (shortProducts.Count > 0)
            return StockReservation.Failed(orderId, storeId,
                $"Stock insuficiente para: {string.Join(", ", shortProducts)}", now);

        foreach (var (productId, quantity) in totals)
        {
            var result = stock[productId].Reserve(quantity);
            if (result.IsFailure) // imposible: se comprobó arriba
                throw new InvalidOperationException(result.Error.Message);
        }

        return StockReservation.Succeeded(orderId, storeId, now);
    }
}