using MediatR;
using OrderFlow.BuildingBlocks;
using OrderFlow.Inventory.Application.Abstractions;
using OrderFlow.Inventory.Domain.Stock;

namespace OrderFlow.Inventory.Application.Stock;

public sealed record ReleaseStockCommand(Guid OrderId, Guid StoreId, IReadOnlyList<StockRequest> Lines) : IRequest<Result>;

internal sealed class ReleaseStockHandler(
    IStockRepository stock,
    IStockReservationRepository reservations,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IRequestHandler<ReleaseStockCommand, Result>
{
    public async Task<Result> Handle(ReleaseStockCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var reservation = await reservations.GetByOrderIdAsync(command.OrderId, cancellationToken);

        if (reservation is null)
        {
            reservations.Add(StockReservation.Tombstone(command.OrderId, command.StoreId, now));
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }

        if (reservation.Status != ReservationStatus.Reserved)
            return Result.Success(); // fallida, ya liberada o tombstone: no hay nada que devolver

        var totals = command.Lines.GroupBy(l => l.ProductId).ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));
        var items = await stock.GetForStoreAsync(command.StoreId, totals.Keys.ToList(), cancellationToken);

        foreach (var (productId, quantity) in totals)
        {
            var released = items[productId].Release(quantity);
            if (released.IsFailure)
                return released;
        }

        var result = reservation.Release(now);
        if (result.IsFailure)
            return result;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}