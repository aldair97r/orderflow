using MediatR;
using Microsoft.Extensions.Logging;
using OrderFlow.BuildingBlocks.Infrastructure.Messaging;
using OrderFlow.Inventory.Contracts;
using OrderFlow.Ordering.Application.Orders;
using OrderFlow.Ordering.Infrastructure.Persistence;

namespace OrderFlow.Ordering.Infrastructure.Messaging;

public sealed class ConfirmOrderOnStockReservedConsumer(
    OrderingDbContext db, TimeProvider clock, ISender sender, ILogger<ConfirmOrderOnStockReservedConsumer> logger)
    : IdempotentConsumer<StockReservedIntegrationEvent, OrderingDbContext>(db, clock)
{
    protected override async Task HandleAsync(StockReservedIntegrationEvent message, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ConfirmOrderCommand(message.OrderId), cancellationToken);
        if (result.IsFailure)
            logger.LogWarning("No se confirmó el pedido {OrderId}: {ErrorCode}", message.OrderId, result.Error.Code);
    }
}