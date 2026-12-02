using MediatR;
using OrderFlow.BuildingBlocks;
using OrderFlow.Ordering.Application.Abstractions;
using OrderFlow.Ordering.Domain.Common;

namespace OrderFlow.Ordering.Application.Orders;

public enum OrderAction { StartPreparation, MarkReady, CompletePickup }

public sealed record AdvanceOrderCommand(Guid OrderId, Guid ManagerStoreId, OrderAction Action) : IRequest<Result>;

internal sealed class AdvanceOrderHandler(IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock)
    : IRequestHandler<AdvanceOrderCommand, Result>
{
    public async Task<Result> Handle(AdvanceOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(new OrderId(command.OrderId), cancellationToken);
        if (order is null || order.StoreId != new StoreId(command.ManagerStoreId))
            return OrderApplicationErrors.NotFound(command.OrderId);

        var now = clock.GetUtcNow();
        var result = command.Action switch
        {
            OrderAction.StartPreparation => order.StartPreparation(now),
            OrderAction.MarkReady => order.MarkReady(now),
            OrderAction.CompletePickup => order.CompletePickup(now),
            _ => throw new ArgumentOutOfRangeException(nameof(command), command.Action, null),
        };
        if (result.IsFailure)
            return result;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}