using MediatR;
using OrderFlow.BuildingBlocks;
using OrderFlow.Ordering.Application.Abstractions;
using OrderFlow.Ordering.Domain.Common;

namespace OrderFlow.Ordering.Application.Orders;

public sealed record ConfirmOrderCommand(Guid OrderId) : IRequest<Result>;

internal sealed class ConfirmOrderHandler(IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock)
    : IRequestHandler<ConfirmOrderCommand, Result>
{
    public async Task<Result> Handle(ConfirmOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(new OrderId(command.OrderId), cancellationToken);
        if (order is null)
            return OrderApplicationErrors.NotFound(command.OrderId);

        var result = order.Confirm(clock.GetUtcNow());
        if (result.IsFailure)
            return result;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}