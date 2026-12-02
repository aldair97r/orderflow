using OrderFlow.BuildingBlocks;
using OrderFlow.BuildingBlocks.Infrastructure.Messaging;
using OrderFlow.Inventory.Contracts;
using OrderFlow.Inventory.Domain.Stock;

namespace OrderFlow.Inventory.Infrastructure.Messaging;

internal sealed class InventoryIntegrationEventMapper : IIntegrationEventMapper
{
    public IEnumerable<object> Map(IHasDomainEvents aggregate, IDomainEvent domainEvent) => domainEvent switch
    {
        StockReserved e => new object[] { new StockReservedIntegrationEvent(e.OrderId, e.OccurredAt) },
        StockReservationFailed e => new object[] { new StockReservationFailedIntegrationEvent(e.OrderId, e.Reason, e.OccurredAt) },
        _ => Array.Empty<object>(),
    };
}