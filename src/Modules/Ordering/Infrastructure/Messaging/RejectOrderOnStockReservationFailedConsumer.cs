using MediatR;
using Microsoft.Extensions.Logging;
using OrderFlow.BuildingBlocks.Infrastructure.Messaging;
using OrderFlow.Inventory.Contracts;
using OrderFlow.Ordering.Application.Orders;
using OrderFlow.Ordering.Infrastructure.Persistence;

namespace OrderFlow.Ordering.Infrastructure.Messaging;

public sealed class RejectOrderOnStockReservationFailedConsumer(
    OrderingDbContext db, TimeProvider clock, ISender sender, ILogger<RejectOrderOnStockReservationFailedConsumer> logger)
    : IdempotentConsumer<StockReservationFailedIntegrationEvent, OrderingDbContext>(db, clock)
{
    protected override async Task HandleAsync(StockReservationFailedIntegrationEvent message, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RejectOrderCommand(message.OrderId, message.Reason), cancellationToken);
        if (result.IsFailure)
            logger.LogWarning("No se rechazó el pedido {OrderId}: {ErrorCode}", message.OrderId, result.Error.Code);
    }
}