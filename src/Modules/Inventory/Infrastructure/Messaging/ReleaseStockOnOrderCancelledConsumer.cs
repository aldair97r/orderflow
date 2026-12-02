using MediatR;
using OrderFlow.BuildingBlocks.Infrastructure.Messaging;
using OrderFlow.Inventory.Application.Stock;
using OrderFlow.Inventory.Domain.Stock;
using OrderFlow.Inventory.Infrastructure.Persistence;
using OrderFlow.Ordering.Contracts;

namespace OrderFlow.Inventory.Infrastructure.Messaging;

public sealed class ReleaseStockOnOrderCancelledConsumer(InventoryDbContext db, TimeProvider clock, ISender sender)
    : IdempotentConsumer<OrderCancelledIntegrationEvent, InventoryDbContext>(db, clock)
{
    protected override async Task HandleAsync(OrderCancelledIntegrationEvent message, CancellationToken cancellationToken)
    {
        var command = new ReleaseStockCommand(message.OrderId, message.StoreId,
            [.. message.Lines.Select(l => new StockRequest(l.ProductId, l.Quantity))]);

        var result = await sender.Send(command, cancellationToken);
        if (result.IsFailure)
            throw new InvalidOperationException(result.Error.Message);
    }
}