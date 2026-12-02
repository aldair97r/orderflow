using OrderFlow.Inventory.Domain.Stock;

namespace OrderFlow.Inventory.Application.Abstractions;

public interface IStockRepository
{
    Task<IReadOnlyDictionary<Guid, StockItem>> GetForStoreAsync(
        Guid storeId, IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken);
}

public interface IStockReservationRepository
{
    Task<StockReservation?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken);
    void Add(StockReservation reservation);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}