using MediatR;
using OrderFlow.BuildingBlocks;
using OrderFlow.Inventory.Application.Abstractions;
using OrderFlow.Inventory.Domain.Stock;

namespace OrderFlow.Inventory.Application.Stock;

public sealed record ReserveStockCommand(Guid OrderId, Guid StoreId, IReadOnlyList<StockRequest> Lines) : IRequest<Result>;

internal sealed class ReserveStockHandler(
    IStockRepository stock,
    IStockReservationRepository reservations,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IRequestHandler<ReserveStockCommand, Result>
{
    public async Task<Result> Handle(ReserveStockCommand command, CancellationToken cancellationToken)
    {
        // Ya existe una reserva o una tombstone para este pedido: no se vuelve a reservar.
        if (await reservations.GetByOrderIdAsync(command.OrderId, cancellationToken) is not null)
            return Result.Success();

        var productIds = command.Lines.Select(l => l.ProductId).Distinct().ToList();
        var items = await stock.GetForStoreAsync(command.StoreId, productIds, cancellationToken);

        var reservation = StockAllocator.Allocate(command.OrderId, command.StoreId, command.Lines, items, clock.GetUtcNow());
        reservations.Add(reservation);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}