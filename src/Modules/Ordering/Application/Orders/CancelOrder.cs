using MediatR;
using OrderFlow.BuildingBlocks;
using OrderFlow.Ordering.Application.Abstractions;
using OrderFlow.Ordering.Domain.Common;

namespace OrderFlow.Ordering.Application.Orders;

public sealed record CancelOrderCommand(Guid OrderId, Guid CustomerId) : IRequest<Result>;

internal sealed class CancelOrderHandler(IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock)
    : IRequestHandler<CancelOrderCommand, Result>
{
    public async Task<Result> Handle(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(new OrderId(command.OrderId), cancellationToken);
        if (order is null || order.CustomerId != new CustomerId(command.CustomerId))
            return OrderApplicationErrors.NotFound(command.OrderId);

        var result = order.Cancel(clock.GetUtcNow());
        if (result.IsFailure)
            return result;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}