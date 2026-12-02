using MediatR;
using OrderFlow.BuildingBlocks.Infrastructure.Messaging;
using OrderFlow.Inventory.Application.Stock;
using OrderFlow.Inventory.Domain.Stock;
using OrderFlow.Inventory.Infrastructure.Persistence;
using OrderFlow.Ordering.Contracts;

namespace OrderFlow.Inventory.Infrastructure.Messaging;

public sealed class ReserveStockOnOrderPlacedConsumer(InventoryDbContext db, TimeProvider clock, ISender sender)
    : IdempotentConsumer<OrderPlacedIntegrationEvent, InventoryDbContext>(db, clock)
{
    protected override async Task HandleAsync(OrderPlacedIntegrationEvent message, CancellationToken cancellationToken)
    {
        var command = new ReserveStockCommand(message.OrderId, message.StoreId,
            [.. message.Lines.Select(l => new StockRequest(l.ProductId, l.Quantity))]);

        var result = await sender.Send(command, cancellationToken);
        if (result.IsFailure)
            throw new InvalidOperationException(result.Error.Message);
    }
}