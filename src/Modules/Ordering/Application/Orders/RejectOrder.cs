using MediatR;
using OrderFlow.BuildingBlocks;
using OrderFlow.Ordering.Application.Abstractions;
using OrderFlow.Ordering.Domain.Common;

namespace OrderFlow.Ordering.Application.Orders;

public sealed record RejectOrderCommand(Guid OrderId, string Reason) : IRequest<Result>;

internal sealed class RejectOrderHandler(IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock)
    : IRequestHandler<RejectOrderCommand, Result>
{
    public async Task<Result> Handle(RejectOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(new OrderId(command.OrderId), cancellationToken);
        if (order is null)
            return OrderApplicationErrors.NotFound(command.OrderId);

        var result = order.Reject(command.Reason, clock.GetUtcNow());
        if (result.IsFailure)
            return result;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}