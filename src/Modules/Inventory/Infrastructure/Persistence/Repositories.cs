using Microsoft.EntityFrameworkCore;
using OrderFlow.Inventory.Application.Abstractions;
using OrderFlow.Inventory.Domain.Stock;

namespace OrderFlow.Inventory.Infrastructure.Persistence;

internal sealed class StockRepository(InventoryDbContext db) : IStockRepository
{
    public async Task<IReadOnlyDictionary<Guid, StockItem>> GetForStoreAsync(
        Guid storeId, IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken)
    {
        var ids = productIds.ToList();
        var items = await db.StockItems
            .Where(s => s.StoreId == storeId && ids.Contains(s.ProductId))
            .ToListAsync(cancellationToken);

        return items.ToDictionary(s => s.ProductId);
    }
}

internal sealed class StockReservationRepository(InventoryDbContext db) : IStockReservationRepository
{
    public Task<StockReservation?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken) =>
        db.StockReservations.SingleOrDefaultAsync(r => r.OrderId == orderId, cancellationToken);

    public void Add(StockReservation reservation) => db.StockReservations.Add(reservation);
}